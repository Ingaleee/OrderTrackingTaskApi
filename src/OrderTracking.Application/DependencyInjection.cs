using Microsoft.Extensions.DependencyInjection;
using OrderTracking.Application.Tasks.CompleteTask;
using OrderTracking.Application.Tasks.CreateTask;
using OrderTracking.Application.Tasks.DeleteTask;
using OrderTracking.Application.Tasks.GetTasks;

namespace OrderTracking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateTaskHandler>();
        services.AddScoped<GetTasksHandler>();
        services.AddScoped<CompleteTaskHandler>();
        services.AddScoped<DeleteTaskHandler>();

        return services;
    }
}
