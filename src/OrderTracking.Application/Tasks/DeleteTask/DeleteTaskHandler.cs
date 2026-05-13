using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Abstractions;

namespace OrderTracking.Application.Tasks.DeleteTask;

public sealed class DeleteTaskHandler
{
    private readonly IAppDbContext _dbContext;

    public DeleteTaskHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DeleteTaskResult> HandleAsync(DeleteTaskCommand command, CancellationToken cancellationToken)
    {
        var task = await _dbContext.Tasks
            .SingleOrDefaultAsync(x => x.Id == command.Id, cancellationToken);

        if (task is null)
        {
            return DeleteTaskResult.NotFound();
        }

        _dbContext.Tasks.Remove(task);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DeleteTaskResult.NotFound();
        }

        return DeleteTaskResult.Deleted();
    }
}
