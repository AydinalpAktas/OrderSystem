using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderSystem.Messaging.BackgroundServices;

// Base that handles the common logic for all consumers
public abstract class ConsumerBase<TMessage> : BackgroundService
{
    private readonly RabbitMQConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ConsumerBase<TMessage>> _logger;

    protected abstract string QueueName { get; }

    public ConsumerBase(RabbitMQConnection connection, IServiceScopeFactory scopeFactory, ILogger<ConsumerBase<TMessage>> logger)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected abstract Task HandleMessageAsync(TMessage message, IServiceProvider services, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await using var channel = await _connection.CreateChannelAsync(ct);
        await channel.BasicQosAsync(0, 1, false, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<TMessage>(ea.Body.Span, MessagingJson.Options)!;

                using var scope = _scopeFactory.CreateScope();
                await HandleMessageAsync(message, scope.ServiceProvider, ct);

                await channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message from {Queue}", QueueName);
                await channel.BasicNackAsync(ea.DeliveryTag, false, false, ct);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer, ct);

        await Task.Delay(Timeout.Infinite, ct);
    }
}
