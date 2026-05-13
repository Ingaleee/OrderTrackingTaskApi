using System.Collections.Concurrent;
using OrderTracking.Application.Abstractions;
using OrderTracking.Contracts.Events;

namespace OrderTracking.Presentation.Api.Tests;

public sealed class SpyTaskEventPublisher : ITaskEventPublisher
{
    private readonly ConcurrentQueue<TaskCompletedIntegrationEvent> _publishedEvents = new();

    public IReadOnlyCollection<TaskCompletedIntegrationEvent> PublishedEvents => _publishedEvents.ToArray();

    public void Clear()
    {
        _publishedEvents.Clear();
    }

    public ValueTask PublishAsync(TaskCompletedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        _publishedEvents.Enqueue(integrationEvent);
        return ValueTask.CompletedTask;
    }
}
