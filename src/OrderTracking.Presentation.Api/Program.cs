using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using OrderTracking.Application;
using OrderTracking.Infrastructure;
using OrderTracking.Infrastructure.Messaging;
using OrderTracking.Infrastructure.Persistence;
using OrderTracking.Presentation.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options =>
{
    options.ThrowOnBadRequest = false;
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOptions<HostOptions>()
    .Configure<IOptions<RabbitMqOptions>>((hostOptions, rabbitOptions) =>
    {
        hostOptions.ShutdownTimeout = rabbitOptions.Value.ShutdownTimeout;
    });

var app = builder.Build();

app.UseExceptionHandler();

if (!app.Environment.IsEnvironment("Testing"))
{
    await app.Services.MigrateDatabaseAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithTags("System");

app.MapTasksEndpoints();

await app.RunAsync();

public partial class Program;
