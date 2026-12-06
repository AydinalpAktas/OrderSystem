using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.PaymentConsumers;

public class PaymentOrderCreatedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentOrderCreatedConsumer> _logger) : ConsumerBase<OrderCreated>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.PaymentOrderCreatedQueue;

    protected override async Task HandleMessageAsync(OrderCreated message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received OrderCreated for order {OrderId}", message.OrderId);
        var payment = services.GetRequiredService<PaymentService>();
        await payment.ConfirmAsync(message.PaymentId, ct);
    }
}