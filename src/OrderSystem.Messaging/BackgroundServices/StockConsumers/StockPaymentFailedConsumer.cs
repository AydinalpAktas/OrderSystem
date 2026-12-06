using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.StockConsumers;

public class StockPaymentFailedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<StockPaymentFailedConsumer> _logger) : ConsumerBase<PaymentFailed>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.StockPaymentFailedQueue;

    protected override async Task HandleMessageAsync(PaymentFailed message, IServiceProvider services, CancellationToken ct)
    {
        _logger.LogInformation("Received PaymentFailed for order {OrderId}", message.OrderId);
        var stock = services.GetRequiredService<StockService>();
        await stock.RestoreAsync(message.OrderId, ct);
    }
}