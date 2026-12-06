using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderSystem.Messaging.BackgroundServices.OrderConsumers;
using OrderSystem.Messaging.BackgroundServices.PaymentConsumers;
using OrderSystem.Messaging.BackgroundServices.StockConsumers;

namespace OrderSystem.Messaging;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<RabbitMQSettings>(config.GetSection("RabbitMq"));
        services.AddSingleton<RabbitMQConnection>();
        services.AddSingleton<IMessagePublisher, MessagePublisher>();

        services.AddScoped<OrderService>();
        services.AddScoped<StockService>();
        services.AddScoped<PaymentService>();

        services.AddHostedService<TopologyInitializer>();

        services.AddHostedService<OrderPaymentConfirmedConsumer>();
        services.AddHostedService<OrderPaymentFailedConsumer>();
        services.AddHostedService<OrderStockReservedConsumer>();
        services.AddHostedService<OrderStockFailedConsumer>();

        services.AddHostedService<StockOrderCreatedConsumer>();
        services.AddHostedService<StockOrderCancelledConsumer>();
        services.AddHostedService<StockPaymentFailedConsumer>();
        services.AddHostedService<ProductRenewedConsumer>();

        services.AddHostedService<PaymentOrderCreatedConsumer>();
        services.AddHostedService<PaymentOrderCancelledConsumer>();
        services.AddHostedService<PaymentStockFailedConsumer>();

        return services;
    }
}