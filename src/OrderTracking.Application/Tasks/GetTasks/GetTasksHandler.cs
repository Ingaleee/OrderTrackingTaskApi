using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Abstractions;
using OrderTracking.Application.Tasks.Mapping;
using OrderTracking.Contracts.Responses;

namespace OrderTracking.Application.Tasks.GetTasks;

public sealed class GetTasksHandler
{
    private readonly IAppDbContext _dbContext;

    public GetTasksHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TaskResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var tasks = await _dbContext.Tasks
            .AsNoTracking()
            .OrderByDescending(task => task.CreatedAt)
            .ThenBy(task => task.Id)
            .ToListAsync(cancellationToken);

        return tasks.Select(TaskMappings.ToResponse).ToList();
    }
}
