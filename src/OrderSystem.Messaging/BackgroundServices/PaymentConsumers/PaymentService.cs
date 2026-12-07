using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderSystem.Contracts;
using OrderSystem.Data.Models;

namespace OrderSystem.Messaging.BackgroundServices.PaymentConsumers;

public class PaymentService
{
    private readonly IMessagePublisher _publisher;
    private readonly OnlineOrderDbContext _db;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IMessagePublisher publisher, OnlineOrderDbContext db, ILogger<PaymentService> logger)
    {
        _publisher = publisher;
        _db = db;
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

    public async Task ConfirmAsync(int paymentId, CancellationToken ct = default)
    {
        var payment = await _db.Payments
            .FirstOrDefaultAsync(p => p.PaymentId == paymentId, ct);

        if (payment == null)
        {
            _logger.LogError("Payment {PaymentId} not found", paymentId);
            return;
        }

        // Order <-1---1-> Payment
        var order = await _db.Orders
            .Where(o => o.PaymentId == paymentId)
            .FirstOrDefaultAsync(ct);

        if (order == null)
        {
            _logger.LogError("Payment {PaymentId}: Has no order", paymentId);
            return;
        }

        // Concurrent action failure protection layer 1
        if (order.Status != OrderStatus.Created)
        {
            _logger.LogInformation("Order already handled {OrderId}", order.OrderId);
            return;
        }
        else if (order.PaymentConfirmed || payment.Status != PaymentStatus.Received)
        {
            _logger.LogInformation("Payment already handled {PaymentId}", paymentId);
            return;
        }

        // No real credit card or anything to check this is just a simulation for
        // a bank that rejects the credit cards with 4 "0" characters at the end
        if (string.IsNullOrEmpty(payment.CreditCardNo) || payment.CreditCardNo.EndsWith("0000"))
        {
            string failure = "Credit card rejected";

            // Concurrent action failure protection layer 1.1 (Situational)
            var failed = await _db.Payments
                .Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Received)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.Failed), ct);

            if (failed == 0)
            {
                _logger.LogInformation("Payment already handled {PaymentId}", paymentId);
                return;
            }

            await _publisher.PublishAsync(new PaymentFailed(Guid.NewGuid(), paymentId, order.OrderId, failure));

            _logger.LogWarning("Payment {PaymentId} failed for order {OrderId}: {Reason}", paymentId, order.OrderId, failure);
            return;
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // Concurrent action failure protection layer 2
        var confirmed = await _db.Payments
            .Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Received)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.Confirmed), ct);

        var orderConfirmed = 0;

        if (confirmed != 0)
        {
            orderConfirmed = await _db.Orders
                .Where(o => o.OrderId == order.OrderId && o.Status == OrderStatus.Created)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.PaymentConfirmed, true), ct);
        }

        if (confirmed == 0 || orderConfirmed == 0)
        {
            await tx.RollbackAsync(ct);
            _logger.LogInformation("Order {OrderId}: No longer active, payment {PaymentId} confirmation rolled back", order.OrderId, paymentId);
            return;
        }

        await tx.CommitAsync(ct);

        // Concurrent action failure protection layer 3
        if (await IsOrderDeadAsync(order.OrderId, ct))
        {
            await tx.DisposeAsync();
            await CancelOrRefundAsync(order.OrderId, ct);
            return;
        }

        await _publisher.PublishAsync(new PaymentConfirmed(MessageId: Guid.NewGuid(), OrderId: order.OrderId, PaymentId: paymentId));
        _logger.LogInformation("Payment {PaymentId}: Confirmed for Order {OrderId}", paymentId, order.OrderId);
    }

    public async Task CancelOrRefundAsync(int orderId, CancellationToken ct = default)
    {
        var paymentId = await _db.Orders
            .Where(o => o.OrderId == orderId)
            .Select(o => (int?)o.PaymentId)
            .FirstOrDefaultAsync(ct);

        if (paymentId == null)
        {
            _logger.LogError("Order {OrderId}: No payment found", orderId);
            return;
        }

        // Card not evaluated yet
        var cancelled = await _db.Payments
            .Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Received)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.Cancelled), ct);

        if (cancelled > 0)
        {
            _logger.LogInformation("Order {OrderId}: Payment {PaymentId} cancelled", orderId, paymentId);
            return;
        }

        // Money was taken
        var refunded = await _db.Payments
            .Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Confirmed)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.Refunded), ct);

        string log;
        if (refunded > 0)
        {
            log = $"Order {orderId}: Payment {paymentId} refunded";
        }
        else
        {
            log = $"Order {orderId}: Payment {paymentId} needs no cancel or refund";
        }

        _logger.LogInformation(log);
    }
}
