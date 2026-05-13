namespace OrderTracking.Application.Tasks.CreateTask;

public sealed record CreateTaskCommand(string? Title, string? Priority);
