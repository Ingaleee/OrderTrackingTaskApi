namespace OrderTracking.Contracts.Requests;

public sealed record CreateTaskRequest(string? Title, string? Priority = null);
