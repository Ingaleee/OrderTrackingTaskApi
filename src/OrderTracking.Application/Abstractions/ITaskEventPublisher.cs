using OrderTracking.Contracts.Events;

namespace OrderTracking.Application.Abstractions;

public interface ITaskEventPublisher
{
    ValueTask PublishAsync(TaskCompletedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}
