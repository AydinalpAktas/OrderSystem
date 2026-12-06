using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderSystem.Messaging.BackgroundServices;

namespace OrderSystem.Messaging;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<RabbitMQSettings>(config.GetSection("RabbitMq"));
        services.AddSingleton<RabbitMQConnection>();
        services.AddSingleton<IMessagePublisher, MessagePublisher>();

        services.AddHostedService<TopologyInitializer>();
        services.AddHostedService<StockOrderCreatedConsumer>();
        // TODO: Add consumers after implementing them
        return services;
    }
}