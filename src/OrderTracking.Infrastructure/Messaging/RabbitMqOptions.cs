namespace OrderTracking.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public string ExchangeName { get; init; } = "task.events";
    public string RoutingKey { get; init; } = "task.completed";
    public int QueueCapacity { get; init; } = 1024;
    public TimeSpan ShutdownTimeout { get; init; } = TimeSpan.FromSeconds(5);
}
