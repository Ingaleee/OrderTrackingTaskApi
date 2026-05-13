using OrderTracking.Contracts.Responses;
using OrderTracking.Domain.Entities;

namespace OrderTracking.Application.Tasks.Mapping;

internal static class TaskMappings
{
    public static TaskResponse ToResponse(TaskItem task)
    {
        return new TaskResponse(
            task.Id,
            task.Title,
            task.IsCompleted,
            task.CreatedAt,
            task.CompletedAt,
            task.Priority.ToString());
    }
}
