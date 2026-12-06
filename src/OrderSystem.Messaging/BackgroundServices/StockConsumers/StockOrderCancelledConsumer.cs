using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.StockConsumers;

public class StockOrderCancelledConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<StockOrderCancelledConsumer> _logger) : ConsumerBase<OrderCancelled>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.StockOrderCancelledQueue;

    protected override async Task HandleMessageAsync(OrderCancelled message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received OrderCancelled for order {OrderId}", message.OrderId);
        var stock = services.GetRequiredService<StockService>();
        await stock.RestoreAsync(message.OrderId, ct);
    }
}