using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.PaymentConsumers;

public class PaymentStockFailedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentStockFailedConsumer> _logger) : ConsumerBase<StockFailed>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.PaymentStockFailedQueue;

    protected override async Task HandleMessageAsync(StockFailed message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received StockFailed for order {OrderId}", message.OrderId);
        var payment = services.GetRequiredService<PaymentService>();
        await payment.CancelOrRefundAsync(message.OrderId, ct);
    }
}