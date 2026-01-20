using MassTransit;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using WebhookGateway.Application;
using WebhookGateway.Application.Common.Interfaces;
using WebhookGateway.Domain;
using WebhookGateway.Infrastructure.Messaging;
using WebhookGateway.Infrastructure.Persistence;
using WebhookGateway.Infrastructure.Providers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<WebhookProcessor>();

builder.Services.AddDbContext<WebhookDbContext>(options =>
    options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))));

builder.Services.AddScoped<IRawWebhookRepository, EfRawWebhookRepository>();

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis") ?? "localhost"));
builder.Services.AddScoped<IIdempotencyGuard, RedisIdempotencyGuard>();

builder.Services.AddMassTransit(x =>
{
    x.UsingRabbitMq((context, cfg) =>
    {
        var host = builder.Configuration.GetConnectionString("RabbitMq") ?? "localhost";
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });
        
        cfg.ConfigureEndpoints(context);
    });
});
builder.Services.AddScoped<IInboundWebhookPublisher, MassTransitPublisher>();

builder.Services.AddScoped<IWebhookProviderAdapter, DemoWebhookAdapter>();


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
