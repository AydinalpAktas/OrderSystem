using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.OrderConsumers;

public class OrderPaymentFailedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderPaymentFailedConsumer> _logger) : ConsumerBase<PaymentFailed>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.OrderPaymentFailedQueue;

    protected override async Task HandleMessageAsync(PaymentFailed message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received PaymentFailed for order {OrderId}", message.OrderId);
        var order = services.GetRequiredService<OrderService>();
        await order.FailAsync(message.OrderId, message.Reason, ct);
    }
}