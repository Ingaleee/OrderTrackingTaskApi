using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Abstractions;
using OrderTracking.Contracts.Events;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.Application.Tasks.CompleteTask;

public sealed class CompleteTaskHandler
{
    private readonly IAppDbContext _dbContext;
    private readonly IClock _clock;
    private readonly ITaskEventPublisher _eventPublisher;

    public CompleteTaskHandler(
        IAppDbContext dbContext,
        IClock clock,
        ITaskEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _clock = clock;
        _eventPublisher = eventPublisher;
    }

    public async Task<CompleteTaskResult> HandleAsync(CompleteTaskCommand command, CancellationToken cancellationToken)
    {
        var task = await _dbContext.Tasks
            .SingleOrDefaultAsync(x => x.Id == command.Id, cancellationToken);

        if (task is null)
        {
            return CompleteTaskResult.NotFound();
        }

        if (task.IsCompleted)
        {
            return CompleteTaskResult.AlreadyCompleted();
        }

        try
        {
            task.Complete(_clock.UtcNow);
        }
        catch (DomainException)
        {
            return CompleteTaskResult.AlreadyCompleted();
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await ResolveConcurrencyConflictAsync(command.Id, cancellationToken);
        }

        var completedEvent = new TaskCompletedIntegrationEvent(
            task.Id,
            task.Title,
            task.CompletedAt!.Value,
            task.Priority.ToString());

        await _eventPublisher.PublishAsync(completedEvent, CancellationToken.None);

        return CompleteTaskResult.Success();
    }

    private async Task<CompleteTaskResult> ResolveConcurrencyConflictAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var freshTask = await _dbContext.Tasks
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == taskId, cancellationToken);

        if (freshTask is null)
        {
            return CompleteTaskResult.NotFound();
        }

        return CompleteTaskResult.AlreadyCompleted();
    }
}
