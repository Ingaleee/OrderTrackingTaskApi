namespace OrderTracking.Contracts.Events;

public sealed record TaskCompletedIntegrationEvent(
    Guid TaskId,
    string Title,
    DateTimeOffset CompletedAt,
    string Priority);
