using OrderTracking.Application.Abstractions;
using OrderTracking.Application.Common;
using OrderTracking.Application.Tasks.Mapping;
using OrderTracking.Domain.Entities;
using OrderTracking.Domain.Enums;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.Application.Tasks.CreateTask;

public sealed class CreateTaskHandler
{
    private readonly IAppDbContext _dbContext;
    private readonly IClock _clock;

    public CreateTaskHandler(IAppDbContext dbContext, IClock clock)
    {
        _dbContext = dbContext;
        _clock = clock;
    }

    public async Task<CreateTaskResult> HandleAsync(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        var title = command.Title?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            return CreateTaskResult.ValidationFailed(ValidationErrors.ForTitle("Title is required."));
        }

        if (title.Length > 200)
        {
            return CreateTaskResult.ValidationFailed(ValidationErrors.ForTitle("Title must not exceed 200 characters."));
        }

        if (!TryParsePriority(command.Priority, out var priority))
        {
            return CreateTaskResult.ValidationFailed(ValidationErrors.ForPriority("Priority must be Low, Medium or High."));
        }

        try
        {
            var task = TaskItem.Create(title, priority, _clock.UtcNow);

            _dbContext.Tasks.Add(task);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return CreateTaskResult.Success(TaskMappings.ToResponse(task));
        }
        catch (DomainException ex)
        {
            return CreateTaskResult.ValidationFailed(ValidationErrors.ForTitle(ex.Message));
        }
    }

    private static bool TryParsePriority(string? rawPriority, out Priority priority)
    {
        if (string.IsNullOrWhiteSpace(rawPriority))
        {
            priority = Priority.Medium;
            return true;
        }

        return Enum.TryParse(rawPriority.Trim(), ignoreCase: true, out priority)
               && Enum.IsDefined(priority);
    }
}
