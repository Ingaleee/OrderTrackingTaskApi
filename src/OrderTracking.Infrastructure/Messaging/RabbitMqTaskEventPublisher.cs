using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderTracking.Application.Abstractions;
using OrderTracking.Contracts.Events;
using RabbitMQ.Client;

namespace OrderTracking.Infrastructure.Messaging;

public sealed class RabbitMqTaskEventPublisher : ITaskEventPublisher, IHostedService, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqTaskEventPublisher> _logger;
    private readonly Channel<TaskCompletedIntegrationEvent> _queue;
    private readonly CancellationTokenSource _stopTokenSource = new();

    private Task? _workerTask;
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqTaskEventPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqTaskEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;

        _queue = Channel.CreateBounded<TaskCompletedIntegrationEvent>(new BoundedChannelOptions(_options.QueueCapacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });
    }

    public ValueTask PublishAsync(TaskCompletedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (!_queue.Writer.TryWrite(integrationEvent))
        {
            _logger.LogWarning(
                "RabbitMQ publish queue is full or closed. Event for task {TaskId} was dropped.",
                integrationEvent.TaskId);
        }

        return ValueTask.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _workerTask = Task.Run(() => RunAsync(_stopTokenSource.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Writer.TryComplete();

        if (_workerTask is not null)
        {
            using var timeoutSource = new CancellationTokenSource(_options.ShutdownTimeout);

            try
            {
                await _workerTask.WaitAsync(timeoutSource.Token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning(
                    "RabbitMQ publisher did not finish pending publications within {Timeout}. It will be stopped now.",
                    _options.ShutdownTimeout);

                _stopTokenSource.Cancel();
            }
        }

        await CloseRabbitAsync();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var integrationEvent in _queue.Reader.ReadAllAsync(cancellationToken))
            {
                PublishToRabbit(integrationEvent);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RabbitMQ publisher worker stopped unexpectedly.");
        }
    }

    private void PublishToRabbit(TaskCompletedIntegrationEvent integrationEvent)
    {
        try
        {
            EnsureConnected();

            var body = JsonSerializer.SerializeToUtf8Bytes(integrationEvent, JsonSerializerOptions);
            var properties = _channel!.CreateBasicProperties();
            properties.ContentType = "application/json";
            properties.ContentEncoding = "utf-8";
            properties.DeliveryMode = 2;
            properties.MessageId = integrationEvent.TaskId.ToString();
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            _channel.BasicPublish(
                exchange: _options.ExchangeName,
                routingKey: _options.RoutingKey,
                mandatory: false,
                basicProperties: properties,
                body: body);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish task completion event for task {TaskId}. Task is already completed in database.",
                integrationEvent.TaskId);

            ResetRabbit();
        }
    }

    private void EnsureConnected()
    {
        if (_connection?.IsOpen == true && _channel?.IsOpen == true)
        {
            return;
        }

        ResetRabbit();

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            ClientProvidedName = "order-tracking-task-publisher"
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(
            exchange: _options.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            arguments: null);
    }

    private void ResetRabbit()
    {
        try
        {
            _channel?.Close();
        }
        catch
        {
        }

        try
        {
            _connection?.Close();
        }
        catch
        {
        }

        _channel?.Dispose();
        _connection?.Dispose();
        _channel = null;
        _connection = null;
    }

    private Task CloseRabbitAsync()
    {
        ResetRabbit();
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        _queue.Writer.TryComplete();
        _stopTokenSource.Cancel();
        await CloseRabbitAsync();
        _stopTokenSource.Dispose();
    }
}
