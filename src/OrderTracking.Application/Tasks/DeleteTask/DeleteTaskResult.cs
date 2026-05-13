namespace OrderTracking.Application.Tasks.DeleteTask;

public enum DeleteTaskStatus
{
    Deleted,
    NotFound
}

public sealed record DeleteTaskResult(DeleteTaskStatus Status)
{
    public static DeleteTaskResult Deleted() => new(DeleteTaskStatus.Deleted);

    public static DeleteTaskResult NotFound() => new(DeleteTaskStatus.NotFound);
}
