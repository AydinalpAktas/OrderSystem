namespace OrderSystem.Messaging;

using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using OrderSystem.Contracts;
using System.Text.Json;

public class MessagePublisher : IMessagePublisher
{
    private readonly RabbitMQConnection _connection;
    private readonly ILogger<MessagePublisher> _logger;

    // Allows the API to publish messages to the exchange without the exact exchange and routing key
    private static readonly Dictionary<Type, (string exchange, string routingKey)> Routes = new()
    {
        [typeof(OrderCreated)] = (Topology.OrderExchange, Topology.OrderCreatedKey),
        [typeof(OrderCancelled)] = (Topology.OrderExchange, Topology.OrderCancelledKey),
        [typeof(StockReserved)] = (Topology.OrderExchange, Topology.StockReservedKey),
        [typeof(StockFailed)] = (Topology.OrderExchange, Topology.StockFailedKey),
        [typeof(PaymentConfirmed)] = (Topology.OrderExchange, Topology.PaymentConfirmedKey),
        [typeof(PaymentFailed)] = (Topology.OrderExchange, Topology.PaymentFailedKey),

        [typeof(ProductRenewed)] = (Topology.ProductExchange, Topology.ProductRenewedKey)
    };

    public MessagePublisher(RabbitMQConnection connection, ILogger<MessagePublisher> logger)
    {
        _connection = connection;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message) where T : class
    {
        var (exchange, routingKey) = Routes[typeof(T)];
        var body = JsonSerializer.SerializeToUtf8Bytes(message, MessagingJson.Options);
        var properties = new BasicProperties { Persistent = true, ContentType = "application/json" };

        var channel = await _connection.CreateChannelAsync();

        await channel.BasicPublishAsync(exchange, routingKey, false, properties, body);

        _logger.LogInformation("Published {Type} to {Exchange}/{Key}", typeof(T).Name, exchange, routingKey);
    }
}
