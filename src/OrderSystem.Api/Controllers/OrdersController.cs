using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderSystem.Contracts;
using OrderSystem.Data.Models;
using OrderSystem.Messaging;

namespace OrderSystem.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OnlineOrderDbContext _context;
    private readonly IMessagePublisher _publisher;

    public OrdersController(OnlineOrderDbContext context, IMessagePublisher publisher)
    {
        _context = context;
        _publisher = publisher;
    }

    //List user orders
    [HttpGet("/api/users/{userId}/orders")]
    public async Task<IActionResult> GetUserOrders(int userId)
    {
        var userExists = await _context.Users.AnyAsync(u => u.UserId == userId);
        if (!userExists)
        {
            return NotFound(new { error = $"User {userId} not found" });
        }

        var orders = await _context.Orders
            .Where(o => o.UserId == userId)
            .Include(o => o.OrderItems)
                .ThenInclude(i => i.Product)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var result = orders.Select(o => new
        {
            orderId = o.OrderId,
            address = o.Address,
            status = o.Status.Name,
            totalCost = o.TotalCost,
            failureReason = o.FailureReason,
            createdAt = o.CreatedAt,
            items = o.OrderItems.Select(i => new
            {
                productId = i.ProductId,
                productName = i.Product?.ProductName,
                unitPrice = i.UnitPrice,
                amount = i.Amount
            })
        });

        return Ok(new { orders = result });
    }

    //Get the orders status 
    [HttpGet("{orderId}")]
    public async Task<IActionResult> GetOrderStatus(int orderId, CancellationToken ct)
    {
        while (true)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == orderId, ct);

            if (order == null)
            {
                return NotFound(new { error = $"Order {orderId} not found" });
            }

            var status = order.Status.Name;


            if (status.Equals(OrderStatus.Confirmed.Name, StringComparison.OrdinalIgnoreCase))
            {
                await _context.Orders
                    .Where(o => o.OrderId == orderId)
                    .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Completed), ct);
                return Ok(new { orderId = order.OrderId, status = OrderStatus.Completed.Name });
            }

            if (!status.Equals(OrderStatus.Created.Name, StringComparison.OrdinalIgnoreCase))
            {
                return Ok(new { orderId = order.OrderId, status });
            }

            await Task.Delay(250, ct);
        }
    }

    //Creating a order
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Address) ||
            string.IsNullOrWhiteSpace(request.CreditCardNo) ||
            request.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { error = "address, creditCardNo and at least one item are required" });
        }

        var userExists = await _context.Users.AnyAsync(u => u.UserId == request.UserId);
        if (!userExists)
        {
            return NotFound(new { error = $"User {request.UserId} not found" });
        }

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _context.Products
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId);

        if (products.Count != productIds.Count)
        {
            return NotFound(new { error = "One or more products not found" });
        }

        if (request.Items.Any(i => i.Amount <= 0))
        {
            return BadRequest(new { error = "item amount must be greater than 0" });
        }

        //Payment is created so orders can reference it
        var payment = new Payment { CreditCardNo = request.CreditCardNo };
        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        var order = new Order
        {
            UserId = request.UserId,
            Address = request.Address,
            PaymentId = payment.PaymentId,
            CreatedAt = now,
            PaymentConfirmed = false,
            StockReserved = false,
            TotalCost = request.Items.Sum(i => products[i.ProductId].CurrentPrice * i.Amount)
        };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        foreach (var item in request.Items)
        {
            _context.OrderItems.Add(new OrderItem
            {
                OrderId = order.OrderId,
                ProductId = item.ProductId,
                Amount = item.Amount,
                UnitPrice = products[item.ProductId].CurrentPrice // price snapshot
            });
        }
        await _context.SaveChangesAsync();

        await _publisher.PublishAsync(new OrderCreated(
            MessageId: Guid.NewGuid(),
            UserId: order.UserId,
            PaymentId: payment.PaymentId,
            OrderId: order.OrderId,
            CreatedAt: now,
            Items: order.OrderItems.Select(i => new OrderItemMessage(
                ProductId: i.ProductId,
                Amount: i.Amount)).ToList()));

        return StatusCode(202, new
        {
            orderId = order.OrderId,
            status = order.Status.Name,
            totalCost = order.TotalCost,
            createdAt = order.CreatedAt
        });
    }

    //Updating orders
    [HttpPut("{orderId}")]
    public async Task<IActionResult> UpdateOrder(int orderId, [FromBody] UpdateOrderRequest request)
    {
        var order = await _context.Orders.FindAsync(orderId);
        if (order == null)
        {
            return NotFound(new { error = $"Order {orderId} not found" });
        }

        if (string.IsNullOrWhiteSpace(request.Status) && string.IsNullOrWhiteSpace(request.Address))
        {
            return BadRequest(new { error = "status or address is required" });
        }

        OrderStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            status = ParseOrderStatus(request.Status);
            if (status == null)
            {
                return BadRequest(new { error = $"Unknown status: {request.Status}" });
            }

            order.Status = status;

            // Keep the legacy flags in sync for consumers that still read them
            switch (status.Name.ToLowerInvariant())
            {
                case "cancelled":
                    order.FailureReason = "Cancelled by user";
                    break;
                case "failed":
                    order.FailureReason ??= "Failed";
                    break;
                case "confirmed":
                case "completed":
                    order.PaymentConfirmed = true;
                    order.StockReserved = true;
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            order.Address = request.Address;
        }

        await _context.SaveChangesAsync();

        if (status != null && status.Name.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            var items = await _context.OrderItems
                .Where(i => i.OrderId == order.OrderId)
                .Select(i => new OrderItemMessage(i.ProductId, i.Amount))
                .ToListAsync();

            await _publisher.PublishAsync(new OrderCancelled(
                MessageId: Guid.NewGuid(),
                OrderId: order.OrderId,
                PaymentId: order.PaymentId,
                Items: items));
        }

        return Ok(new
        {
            orderId = order.OrderId,
            status = order.Status.Name,
            address = order.Address
        });
    }
    private static OrderStatus? ParseOrderStatus(string? status) => status?.ToLowerInvariant() switch
    {
        "created" => OrderStatus.Created,
        "cancelled" => OrderStatus.Cancelled,
        "failed" => OrderStatus.Failed,
        "confirmed" => OrderStatus.Confirmed,
        "completed" => OrderStatus.Completed,
        _ => null
    };
}

public record CreateOrderRequest(int UserId, string Address, string CreditCardNo, List<OrderItemRequest> Items);
public record OrderItemRequest(int ProductId, int Amount);
public record UpdateOrderRequest(string? Status, string? Address);
