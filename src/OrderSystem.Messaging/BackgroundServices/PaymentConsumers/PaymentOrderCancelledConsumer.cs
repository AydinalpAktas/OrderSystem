using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.PaymentConsumers;

public class PaymentOrderCancelledConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentOrderCancelledConsumer> _logger) : ConsumerBase<OrderCancelled>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.PaymentOrderCancelledQueue;

    protected override async Task HandleMessageAsync(OrderCancelled message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received OrderCancelled for order {OrderId}", message.OrderId);
        var payment = services.GetRequiredService<PaymentService>();
        await payment.CancelOrRefundAsync(message.OrderId, ct);
    }
}