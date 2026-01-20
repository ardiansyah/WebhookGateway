using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using WebhookGateway.Application;
using WebhookGateway.Application.Common.Interfaces;
using WebhookGateway.Domain;
using Xunit;

namespace WebhookGateway.UnitTests;

public class WebhookProcessorTests
{
    private readonly Mock<IWebhookProviderAdapter> _adapterMock;
    private readonly Mock<IRawWebhookRepository> _repositoryMock;
    private readonly Mock<IInboundWebhookPublisher> _publisherMock;
    private readonly Mock<IIdempotencyGuard> _idempotencyGuardMock;
    private readonly Mock<ILogger<WebhookProcessor>> _loggerMock;
    private readonly WebhookProcessor _processor;
    private readonly string _providerName = "TestProvider";

    public WebhookProcessorTests()
    {
        _adapterMock = new Mock<IWebhookProviderAdapter>();
        _adapterMock.Setup(a => a.ProviderName).Returns(_providerName);
        _adapterMock.Setup(a => a.ValidateSignatureAsync(It.IsAny<string>(), It.IsAny<IHeaderDictionary>()))
            .ReturnsAsync(true);
        _adapterMock.Setup(a => a.ExtractIdempotencyKey(It.IsAny<string>()))
            .Returns("key-123");
        
        _repositoryMock = new Mock<IRawWebhookRepository>();
        _publisherMock = new Mock<IInboundWebhookPublisher>();
        _idempotencyGuardMock = new Mock<IIdempotencyGuard>();
        _loggerMock = new Mock<ILogger<WebhookProcessor>>();

        _processor = new WebhookProcessor(
            new[] { _adapterMock.Object },
            _repositoryMock.Object,
            _publisherMock.Object,
            _idempotencyGuardMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessAsync_DuplicateRedis_ReturnsSuccessDuplicate()
    {
        // Arrange
        _idempotencyGuardMock.Setup(x => x.IsDuplicateAsync(_providerName, "key-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _processor.ProcessAsync(_providerName, "{}", new HeaderDictionary());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.IsDuplicate);
        _repositoryMock.Verify(x => x.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<RawWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_DuplicateDB_Processed_ReturnsSuccessDuplicate_AndHealsRedis()
    {
        // Arrange
        _idempotencyGuardMock.Setup(x => x.IsDuplicateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock.Setup(x => x.GetAsync(_providerName, "key-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RawWebhookEvent
            {
                Status = WebhookStatus.Processed,
                IdempotencyKey = "key-123",
                Provider = _providerName
            });

        // Act
        var result = await _processor.ProcessAsync(_providerName, "{}", new HeaderDictionary());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.IsDuplicate);
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<RawWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        _idempotencyGuardMock.Verify(x => x.MarkAsProcessedAsync(_providerName, "key-123", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_DuplicateDB_Failed_RetriesAndReturnsSuccess()
    {
        // Arrange
        var existingEvent = new RawWebhookEvent
        {
            Status = WebhookStatus.Failed,
            IdempotencyKey = "key-123",
            Provider = _providerName
        };

        _idempotencyGuardMock.Setup(x => x.IsDuplicateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock.Setup(x => x.GetAsync(_providerName, "key-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingEvent);

        // Act
        var result = await _processor.ProcessAsync(_providerName, "{}", new HeaderDictionary());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsDuplicate);
        
        // Should NOT add a new event
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<RawWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        
        // Should Publish
        _publisherMock.Verify(x => x.PublishAsync(It.IsAny<IntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        
        // Should Update Status
        _repositoryMock.Verify(x => x.UpdateAsync(It.Is<RawWebhookEvent>(e => e.Status == WebhookStatus.Processed), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_NewEvent_AddsAndReturnsSuccess()
    {
        // Arrange
        _idempotencyGuardMock.Setup(x => x.IsDuplicateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock.Setup(x => x.GetAsync(_providerName, "key-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync((RawWebhookEvent?)null);

        // Act
        var result = await _processor.ProcessAsync(_providerName, "{}", new HeaderDictionary());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsDuplicate);
        
        // Should Add New Event
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<RawWebhookEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        
        // Should Publish
        _publisherMock.Verify(x => x.PublishAsync(It.IsAny<IntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        
        // Should Update Status
        _repositoryMock.Verify(x => x.UpdateAsync(It.Is<RawWebhookEvent>(e => e.Status == WebhookStatus.Processed), It.IsAny<CancellationToken>()), Times.Once);
    }
}
