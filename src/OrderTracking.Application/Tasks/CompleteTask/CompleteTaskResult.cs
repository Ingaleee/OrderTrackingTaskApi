namespace OrderTracking.Application.Tasks.CompleteTask;

public enum CompleteTaskStatus
{
    Success,
    NotFound,
    AlreadyCompleted
}

public sealed record CompleteTaskResult(CompleteTaskStatus Status)
{
    public static CompleteTaskResult Success() => new(CompleteTaskStatus.Success);

    public static CompleteTaskResult NotFound() => new(CompleteTaskStatus.NotFound);

    public static CompleteTaskResult AlreadyCompleted() => new(CompleteTaskStatus.AlreadyCompleted);
}
