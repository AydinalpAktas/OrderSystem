using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.StockConsumers;

public class StockOrderCreatedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<StockOrderCreatedConsumer> _logger) : ConsumerBase<OrderCreated>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.StockOrderCreatedQueue;

    protected override async Task HandleMessageAsync(OrderCreated message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received OrderCreated for order {OrderId}", message.OrderId);
        var stock = services.GetRequiredService<StockService>();
        await stock.ReserveAsync(message.OrderId, ct);
    }
}