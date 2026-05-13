using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Abstractions;
using OrderTracking.Application.Tasks.CompleteTask;
using OrderTracking.Domain.Entities;
using OrderTracking.Domain.Enums;
using Xunit;

namespace OrderTracking.Presentation.Api.Tests;

public sealed class CompleteTaskHandlerConcurrencyTests
{
    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 5, 13, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class ThrowOnceOnCompleteDbContext : DbContext, IAppDbContext
    {
        private bool _throwOnce = true;

        public ThrowOnceOnCompleteDbContext(DbContextOptions<ThrowOnceOnCompleteDbContext> options)
            : base(options)
        {
        }

        public DbSet<TaskItem> Tasks => Set<TaskItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TaskItem>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
                entity.Property(t => t.IsCompleted).IsRequired();
                entity.Property(t => t.CreatedAt).IsRequired();
                entity.Property(t => t.Priority).HasConversion<string>().HasMaxLength(16).IsRequired();
                entity.Property(t => t.Version).IsConcurrencyToken().ValueGeneratedNever();
            });
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var shouldSimulateConflict = _throwOnce
                && ChangeTracker.Entries<TaskItem>().Any(e =>
                    e.State == EntityState.Modified && e.Entity.IsCompleted);

            if (shouldSimulateConflict)
            {
                _throwOnce = false;
                throw new DbUpdateConcurrencyException("Simulated xmin conflict.");
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }

    private static DbContextOptions<ThrowOnceOnCompleteDbContext> BuildOptions()
    {
        return new DbContextOptionsBuilder<ThrowOnceOnCompleteDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
    }

    [Fact]
    public async Task CompleteTask_WhenSaveThrowsConcurrency_ReturnsAlreadyCompleted_AndDoesNotPublish()
    {
        await using var ctx = new ThrowOnceOnCompleteDbContext(BuildOptions());

        var task = TaskItem.Create("race", Priority.Medium, DateTimeOffset.UtcNow);
        ctx.Tasks.Add(task);
        await ctx.SaveChangesAsync();

        var spy = new SpyTaskEventPublisher();
        var handler = new CompleteTaskHandler(ctx, new FixedClock(), spy);

        var result = await handler.HandleAsync(new CompleteTaskCommand(task.Id), CancellationToken.None);

        Assert.Equal(CompleteTaskStatus.AlreadyCompleted, result.Status);
        Assert.Empty(spy.PublishedEvents);
    }
}
