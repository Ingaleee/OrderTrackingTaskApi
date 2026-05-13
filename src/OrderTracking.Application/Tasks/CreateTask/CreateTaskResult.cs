using OrderTracking.Contracts.Responses;

namespace OrderTracking.Application.Tasks.CreateTask;

public sealed record CreateTaskResult(TaskResponse? Task, IReadOnlyDictionary<string, string[]> Errors)
{
    public bool IsSuccess => Task is not null;

    public static CreateTaskResult Success(TaskResponse task)
    {
        return new CreateTaskResult(task, new Dictionary<string, string[]>());
    }

    public static CreateTaskResult ValidationFailed(IReadOnlyDictionary<string, string[]> errors)
    {
        return new CreateTaskResult(null, errors);
    }
}
