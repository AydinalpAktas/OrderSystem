namespace OrderSystem.Messaging;

using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualBasic;
using RabbitMQ.Client;

public class TopologyInitializer : IHostedService
{
    private readonly RabbitMQConnection _connection;

    // Table from API Contract
    private static readonly (string Queue, string Exchange, string Key)[] Bindings =
    [//             Queue                            Exchange                    Key
        (Topology.StockOrderCreatedQueue,     Topology.OrderExchange,   Topology.OrderCreatedKey),
        (Topology.PaymentOrderCreatedQueue,   Topology.OrderExchange,   Topology.OrderCreatedKey),

        (Topology.OrderStockReservedQueue,    Topology.OrderExchange,   Topology.StockReservedKey),

        (Topology.OrderStockFailedQueue,      Topology.OrderExchange,   Topology.StockFailedKey),
        (Topology.PaymentStockFailedQueue,    Topology.OrderExchange,   Topology.StockFailedKey),

        (Topology.OrderPaymentConfirmedQueue, Topology.OrderExchange,   Topology.PaymentConfirmedKey),

        (Topology.OrderPaymentFailedQueue,    Topology.OrderExchange,   Topology.PaymentFailedKey),
        (Topology.StockPaymentFailedQueue,    Topology.OrderExchange,   Topology.PaymentFailedKey),

        (Topology.PaymentRefundsQueue,        Topology.OrderExchange,   Topology.OrderCancelledKey),
        (Topology.StockRestoresQueue,         Topology.OrderExchange,   Topology.OrderCancelledKey),

        (Topology.ProductRenewedQueue,        Topology.ProductExchange, Topology.ProductRenewedKey)
    ];

    public TopologyInitializer(RabbitMQConnection connection)
    {
        _connection = connection;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        await using var channel = await _connection.CreateChannelAsync(ct);
        // Declare exchanges
        await channel.ExchangeDeclareAsync
        (
            Topology.OrderExchange,
            ExchangeType.Direct,
            durable: true,
            cancellationToken: ct
        );

        await channel.ExchangeDeclareAsync
        (
            Topology.ProductExchange,
            ExchangeType.Direct,
            durable: true,
            cancellationToken: ct
        );

        foreach (var (queue, exchange, key) in Bindings)
        {
            await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
            await channel.QueueBindAsync(queue, exchange, key, cancellationToken: ct);
        }
    }

    public Task StopAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }
}