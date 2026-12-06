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
            status = OrderStatusMapper.Derive(o),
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
    public async Task<IActionResult> GetOrderStatus(int orderId)
    {
        var order = await _context.Orders.FindAsync(orderId);
        if (order == null)
        {
            return NotFound(new { error = $"Order {orderId} not found" });
        }

        return Ok(new
        {
            orderId = order.OrderId,
            status = OrderStatusMapper.Derive(order)
        });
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

        var now = DateTime.UtcNow;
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
            messageId: Random.Shared.Next(),
            userId: order.UserId,
            paymentId: payment.PaymentId,
            orderId: order.OrderId,
            createdAt: now));

        return StatusCode(202, new
        {
            orderId = order.OrderId,
            status = "Created",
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

        string status;
        try
        {
            status = OrderStatusMapper.Normalize(request.Status);
        }
        catch (ArgumentException)
        {
            return BadRequest(new { error = $"Unknown status: {request.Status}" });
        }

        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            order.Address = request.Address;
        }

        //cancel reasons with switch case
        switch (status.ToLowerInvariant())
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

        await _context.SaveChangesAsync();

        if (status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            await _publisher.PublishAsync(new OrderCancelled(
                messageId: Random.Shared.Next(),
                orderId: order.OrderId,
                paymentId: order.PaymentId));
        }

        return Ok(new
        {
            orderId = order.OrderId,
            status = status,
            address = order.Address
        });
    }
}

public record CreateOrderRequest(int UserId, string Address, string CreditCardNo, List<OrderItemRequest> Items);
public record OrderItemRequest(int ProductId, int Amount);
public record UpdateOrderRequest(string Status, string? Address);
