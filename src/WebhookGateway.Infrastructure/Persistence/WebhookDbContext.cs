using Microsoft.EntityFrameworkCore;
using WebhookGateway.Domain;

namespace WebhookGateway.Infrastructure.Persistence;

public class WebhookDbContext(DbContextOptions<WebhookDbContext> options) : DbContext(options)
{
    public DbSet<RawWebhookEvent> RawWebhookEvents { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RawWebhookEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.Provider, e.IdempotencyKey }).IsUnique();
        });
    }
}
