using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OrderTracking.Application.Abstractions;
using OrderTracking.Infrastructure.Messaging;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Presentation.Api.Tests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public SpyTaskEventPublisher SpyPublisher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<IAppDbContext>();
            services.RemoveAll<ITaskEventPublisher>();
            services.RemoveAll<RabbitMqTaskEventPublisher>();
            services.RemoveAll<IHostedService>();

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseInMemoryDatabase($"order-tracking-tests-{Guid.NewGuid()}");

            services.AddSingleton(optionsBuilder.Options);

            services.AddScoped<TestAppDbContext>();
            services.AddScoped<AppDbContext>(serviceProvider => serviceProvider.GetRequiredService<TestAppDbContext>());
            services.AddScoped<IAppDbContext>(serviceProvider => serviceProvider.GetRequiredService<TestAppDbContext>());
            services.AddSingleton(SpyPublisher);
            services.AddSingleton<ITaskEventPublisher>(serviceProvider => serviceProvider.GetRequiredService<SpyTaskEventPublisher>());
        });
    }
}
