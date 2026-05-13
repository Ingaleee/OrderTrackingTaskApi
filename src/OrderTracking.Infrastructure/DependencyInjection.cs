using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderTracking.Application.Abstractions;
using OrderTracking.Infrastructure.Messaging;
using OrderTracking.Infrastructure.Persistence;
using OrderTracking.Infrastructure.Time;

namespace OrderTracking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        });

        services.AddScoped<IAppDbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddSingleton<IClock, SystemClock>();

        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddSingleton<RabbitMqTaskEventPublisher>();
        services.AddSingleton<ITaskEventPublisher>(serviceProvider => serviceProvider.GetRequiredService<RabbitMqTaskEventPublisher>());
        services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<RabbitMqTaskEventPublisher>());

        return services;
    }
}
