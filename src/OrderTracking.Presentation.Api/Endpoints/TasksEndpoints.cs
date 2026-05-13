using OrderTracking.Application.Tasks.CompleteTask;
using OrderTracking.Application.Tasks.CreateTask;
using OrderTracking.Application.Tasks.DeleteTask;
using OrderTracking.Application.Tasks.GetTasks;
using OrderTracking.Contracts.Requests;

namespace OrderTracking.Presentation.Api.Endpoints;

public static class TasksEndpoints
{
    public static RouteGroupBuilder MapTasksEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/tasks")
            .WithTags("Tasks");

        group.MapPost("/", CreateTaskAsync)
            .WithName("CreateTask")
            .Produces(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/", GetTasksAsync)
            .WithName("GetTasks")
            .Produces(StatusCodes.Status200OK);

        group.MapPut("/{id:guid}/complete", CompleteTaskAsync)
            .WithName("CompleteTask")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", DeleteTaskAsync)
            .WithName("DeleteTask")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> CreateTaskAsync(
        CreateTaskRequest request,
        CreateTaskHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateTaskCommand(request.Title, request.Priority),
            cancellationToken);

        if (!result.IsSuccess)
        {
            return TypedResults.ValidationProblem(result.Errors);
        }

        return TypedResults.Created($"/tasks/{result.Task!.Id}", result.Task);
    }

    private static async Task<IResult> GetTasksAsync(
        GetTasksHandler handler,
        CancellationToken cancellationToken)
    {
        var tasks = await handler.HandleAsync(cancellationToken);
        return TypedResults.Ok(tasks);
    }

    private static async Task<IResult> CompleteTaskAsync(
        Guid id,
        CompleteTaskHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CompleteTaskCommand(id), cancellationToken);

        return result.Status switch
        {
            CompleteTaskStatus.Success => TypedResults.NoContent(),
            CompleteTaskStatus.NotFound => TypedResults.NotFound(new { message = "Task was not found." }),
            CompleteTaskStatus.AlreadyCompleted => TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Task is already completed.",
                detail: "The task was completed earlier and cannot be completed again."),
            _ => TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    private static async Task<IResult> DeleteTaskAsync(
        Guid id,
        DeleteTaskHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteTaskCommand(id), cancellationToken);

        return result.Status switch
        {
            DeleteTaskStatus.Deleted => TypedResults.NoContent(),
            DeleteTaskStatus.NotFound => TypedResults.NotFound(new { message = "Task was not found." }),
            _ => TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
