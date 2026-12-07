using Microsoft.EntityFrameworkCore;
using OrderSystem.Data.Models;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;

namespace OrderSystem.Messaging.BackgroundServices.StockConsumers;

public class StockService
{
    private readonly IMessagePublisher _publisher;
    private readonly OnlineOrderDbContext _db;
    private readonly ILogger<StockService> _logger;

    public StockService(OnlineOrderDbContext db, IMessagePublisher publisher, ILogger<StockService> logger)
    {
        _db = db;
        _publisher = publisher;
        _logger = logger;
    }

    private async Task<bool> IsOrderDeadAsync(int orderId, CancellationToken ct = default)
    {
        var dead = await _db.Orders
            .AnyAsync(o => o.OrderId == orderId &&
                (o.Status == OrderStatus.Failed || o.Status == OrderStatus.Cancelled), ct) ||
            await _db.Payments
            .AnyAsync(p => p.Order.OrderId == orderId &&
                (p.Status == PaymentStatus.Failed || p.Status == PaymentStatus.Cancelled), ct);
        return dead;
    }

    public async Task ReserveAsync(int orderId, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.OrderId == orderId, ct);

        if (order == null)
        {
            _logger.LogError("Order {OrderId} not found", orderId);
            return;
        }

        // Concurrent action failure protection layer 1
        if (order.StockReserved || order.Status != OrderStatus.Created)
        {
            _logger.LogInformation("Order already handled {OrderId}", orderId);
            return;
        }

        string? failure = null;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        foreach (var item in order.OrderItems.OrderBy(i => i.ProductId))
        {
            var rows = await _db.Products
                .Where(p => p.ProductId == item.ProductId && p.Stock >= item.Amount)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - item.Amount), ct);

            if (rows == 0)
            {
                failure = $"Not enough item {item.ProductId} in stock.";
                break;
            }
        }

        if (failure != null)
        {
            await tx.RollbackAsync(ct);
            _logger.LogWarning("Stock failed for order {OrderId}: {Reason}", orderId, failure);
            await _publisher.PublishAsync(new StockFailed(MessageId: Guid.NewGuid(), OrderId: orderId, Reason: failure));
            return;
        }

        // Concurrent aciton failure protection layer 2
        if (await IsOrderDeadAsync(orderId, ct))
        {
            await tx.RollbackAsync(ct);
            _logger.LogInformation("Order {OrderId}: No longer active, reservation rolled back", orderId);
            return;
        }

        var reserved = await _db.Orders
            .Where(o => o.OrderId == orderId && o.Status == OrderStatus.Created)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.StockReserved, true), ct);

        if (reserved == 0)
        {
            await tx.RollbackAsync(ct);
            _logger.LogInformation("Order {OrderId}: No longer created", orderId);
            return;
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        // Concurrent aciton failure protection layer 3
        if (await IsOrderDeadAsync(orderId, ct))
        {
            await tx.DisposeAsync();
            await RestoreAsync(orderId, ct);
            return;
        }

        await _publisher.PublishAsync(new StockReserved(MessageId: Guid.NewGuid(), OrderId: orderId));
    }

    public async Task RestoreAsync(int orderId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var claimed = await _db.Orders
            .Where(o => o.OrderId == orderId && o.StockReserved)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.StockReserved, false), ct);

        if (claimed == 0)
        {
            _logger.LogInformation("Order {OrderId}: No items to restore", orderId);
            return;
        }

        var items = await _db.Orders
            .Where(o => o.OrderId == orderId)
            .SelectMany(o => o.OrderItems)
            .OrderBy(i => i.ProductId)
            .ToListAsync(ct);

        foreach (var item in items)
        {
            await _db.Products
                .Where(p => p.ProductId == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + item.Amount), ct);
        }

        await tx.CommitAsync(ct);
        _logger.LogInformation("Order {OrderId}: Stock restored for {Count} item(s)", orderId, items.Count);
    }

    public async Task AddAsync(int productId, int amount, CancellationToken ct)
    {
        if (amount <= 0)
        {
            _logger.LogError("Prodcut {ProductId}: Invalid amount {Amount}", productId, amount);
            return;
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var rows = await _db.Products
            .Where(p => p.ProductId == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + amount), ct);

        if (rows == 0)
        {
            await tx.RollbackAsync(ct);
            _logger.LogError("Product {ProductId} not found", productId);
            return;
        }

        await tx.CommitAsync(ct);
        _logger.LogInformation("Product {ProductId}: {Amount} item(s) added to stock", productId, amount);
    }
}