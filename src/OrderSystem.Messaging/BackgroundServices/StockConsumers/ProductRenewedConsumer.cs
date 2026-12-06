using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.StockConsumers;

public class ProductRenewedConsumer(
    RabbitMQConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<ProductRenewedConsumer> _logger) : ConsumerBase<ProductRenewed>(connection, scopeFactory, _logger)
{
    protected override string QueueName { get; } = Topology.ProductRenewedQueue;

    protected override async Task HandleMessageAsync(ProductRenewed message, IServiceProvider services, CancellationToken ct = default)
    {
        _logger.LogInformation("Received ProductRenewed for product {ProductId}", message.ProductId);
        var product = services.GetRequiredService<StockService>();
        await product.AddAsync(message.ProductId, message.Amount, ct);
    }
}