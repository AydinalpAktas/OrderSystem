using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.OrderConsumers;

public class OrderStockFailedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderStockFailedConsumer> _logger) : ConsumerBase<StockFailed>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.OrderStockFailedQueue;

    protected override async Task HandleMessageAsync(StockFailed message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received StockFailed for order {OrderId}", message.OrderId);
        var order = services.GetRequiredService<OrderService>();
        await order.FailAsync(message.OrderId, message.Reason, ct);
    }
}