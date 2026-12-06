using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;
using OrderSystem.Data.Models;
using OrderSystem.Messaging.BackgroundServices.StockConsumers;

namespace OrderSystem.Messaging.BackgroundServices.OrderConsumers;

public class OrderService
{
    private readonly IMessagePublisher _publisher;
    private readonly OnlineOrderDbContext _db;
    private readonly ILogger<StockService> _logger;

    public OrderService(IMessagePublisher publisher, OnlineOrderDbContext db, ILogger<StockService> logger)
    {
        _publisher = publisher;
        _db = db;
        _logger = logger;
    }

    public async Task ConfirmAsync(int orderId, CancellationToken ct = default)
    {
        var rows = await _db.Orders
            .Where(o => o.OrderId == orderId && o.Status == OrderStatus.Created
                     && o.StockReserved && o.PaymentConfirmed)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Confirmed), ct);

        if (rows > 0)
        {
            _logger.LogInformation("Order {OrderId} confirmed", orderId);
            return;
        }

        var state = await _db.Orders.AsNoTracking()
            .Where(o => o.OrderId == orderId)
            .Select(o => new { o.Status, o.StockReserved, o.PaymentConfirmed })
            .FirstOrDefaultAsync(ct);

        if (state == null)
        {
            _logger.LogError("Order {OrderId} not found", orderId);
        }
        else if (state.Status != OrderStatus.Created)
        {
            _logger.LogInformation("Order {OrderId} is already {Status}", orderId, state.Status);
        }
        else
        {
            _logger.LogInformation("Order {OrderId}: waiting for the other side (Stock: {Stock}, Payment: {Payment})",
                orderId, state.StockReserved, state.PaymentConfirmed);
        }
    }

    public async Task FailAsync(int orderId, string reason, CancellationToken ct)
    {
        var rows = await _db.Orders
            .Where(o => o.OrderId == orderId && o.Status == OrderStatus.Created)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Failed)
                .SetProperty(o => o.FailureReason, reason)
                , ct);

        if (rows > 0)
        {
            _logger.LogWarning("Order {OrderId} failed: {Reason}", orderId, reason);
            return;
        }

        var status = await _db.Orders.AsNoTracking()
            .Where(o => o.OrderId == orderId)
            .Select(o => (OrderStatus?)o.Status)
            .FirstOrDefaultAsync(ct);

        if (status == null) 
        {
            _logger.LogError("Order {OrderId} not found", orderId);
        }
        else
        {
            _logger.LogInformation("Order {OrderId} is already {Status} (Failure: '{Reason}' ignored)",
                orderId, status, reason);
        }
    }
}
