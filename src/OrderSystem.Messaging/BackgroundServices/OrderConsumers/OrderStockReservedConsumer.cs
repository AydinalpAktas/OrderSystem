using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.OrderConsumers;

public class OrderStockReservedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderStockReservedConsumer> _logger) : ConsumerBase<StockReserved>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.OrderStockReservedQueue;

    protected override async Task HandleMessageAsync(StockReserved message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received StockReserved for order {OrderId}", message.OrderId);
        var order = services.GetRequiredService<OrderService>();
        await order.ConfirmAsync(message.OrderId, ct);
    }
}