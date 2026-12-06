using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;
using System.Diagnostics;

namespace OrderSystem.Messaging.BackgroundServices.OrderConsumers;

public class OrderPaymentConfirmedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderPaymentConfirmedConsumer> _logger) : ConsumerBase<PaymentConfirmed>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.OrderPaymentConfirmedQueue;

    protected override async Task HandleMessageAsync(PaymentConfirmed message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received PaymentConfirmed for order {OrderId}", message.OrderId);
        var order = services.GetRequiredService<OrderService>();
        await order.ConfirmAsync(message.OrderId, ct);
    }
}