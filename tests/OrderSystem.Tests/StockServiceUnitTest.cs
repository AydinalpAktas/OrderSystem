using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using OrderSystem.Contracts;
using OrderSystem.Data.Models;
using OrderSystem.Messaging;
using OrderSystem.Messaging.BackgroundServices.StockConsumers;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OrderSystem.Tests;

public class StockServiceUnitTest : IDisposable
{
    private readonly TestDbContext _dbContext;
    private readonly Mock<IMessagePublisher> _mockPublisher;
    private readonly Mock<ILogger<StockService>> _mockLogger;
    private readonly StockService _stockService;

    public StockServiceUnitTest()
    {
        var options = new DbContextOptionsBuilder<OnlineOrderDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new TestDbContext(options);
        _mockPublisher = new Mock<IMessagePublisher>();
        _mockLogger = new Mock<ILogger<StockService>>();
        _stockService = new StockService(_dbContext, _mockPublisher.Object, _mockLogger.Object);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    // Test-specific DbContext that overrides OnConfiguring to avoid SqlServer configuration
    private class TestDbContext : OnlineOrderDbContext
    {
        public TestDbContext(DbContextOptions<OnlineOrderDbContext> options)
            : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // Don't configure SqlServer - let the test configuration handle it
            // Suppress transaction warning for InMemory database
            optionsBuilder.ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Ignore record types that are not entities
            modelBuilder.Ignore<OrderStatus>();
            modelBuilder.Ignore<PaymentStatus>();
            modelBuilder.Ignore<UserRole>();
        }
    }

    private async Task<Product> CreateProductAsync(int productId, string name, int stock, decimal price)
    {
        var product = new Product
        {
            ProductId = productId,
            ProductName = name,
            Stock = stock,
            CurrentPrice = price
        };
        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync();
        return product;
    }

    private async Task<Order> CreateOrderAsync(int orderId, OrderStatus status, bool stockReserved = false)
    {
        var order = new Order
        {
            OrderId = orderId,
            Status = status,
            StockReserved = stockReserved,
            Address = "Test Address",
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        return order;
    }

    private async Task<OrderItem> CreateOrderItemAsync(int orderId, int productId, int amount, decimal unitPrice)
    {
        var item = new OrderItem
        {
            OrderId = orderId,
            ProductId = productId,
            Amount = amount,
            UnitPrice = unitPrice
        };
        _dbContext.OrderItems.Add(item);
        await _dbContext.SaveChangesAsync();
        return item;
    }

    private async Task<Payment> CreatePaymentAsync(int paymentId, int orderId, PaymentStatus status)
    {
        var payment = new Payment
        {
            PaymentId = paymentId,
            CreditCardNo = "4111111111111111",
            Status = status,
            Order = await _dbContext.Orders.FindAsync(orderId)
        };
        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync();
        return payment;
    }

    #region Scenario 1: Enough stock

    [Fact]
    public async Task ReserveAsync_WithEnoughStock_DecreasesStockSetsFlagAndPublishesStockReserved()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        await CreateProductAsync(2, "Product 2", 5, 50);
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreateOrderItemAsync(1, 2, 2, 50);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product1 = await _dbContext.Products.FindAsync(1);
        var product2 = await _dbContext.Products.FindAsync(2);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(7, product1!.Stock); // 10 - 3
        Assert.Equal(3, product2!.Stock); // 5 - 2
        Assert.True(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Once);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockFailed>()), Times.Never);
    }

    #endregion

    #region Scenario 2: Second item out of stock - rollback

    [Fact]
    public async Task ReserveAsync_SecondItemOutOfStock_RollsBackFirstItemAndPublishesStockFailed()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        await CreateProductAsync(2, "Product 2", 1, 50); // Only 1 in stock
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreateOrderItemAsync(1, 2, 5, 50); // Requesting 5

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product1 = await _dbContext.Products.FindAsync(1);
        var product2 = await _dbContext.Products.FindAsync(2);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product1!.Stock); // Should be unchanged due to rollback
        Assert.Equal(1, product2!.Stock); // Should be unchanged
        Assert.False(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockFailed>()), Times.Once);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Never);
    }

    #endregion

    #region Scenario 3: Same OrderCreated published twice

    [Fact]
    public async Task ReserveAsync_SameOrderTwice_SecondCallLogsAlreadyHandledAndStockChangesOnce()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act
        await _stockService.ReserveAsync(1);
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(7, product!.Stock); // 10 - 3 (changed only once)
        Assert.True(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Once);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("already handled")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 4: RestoreAsync called twice

    [Fact]
    public async Task RestoreAsync_CalledTwice_StockIncreasesOnlyOnce()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act
        await _stockService.RestoreAsync(1);
        await _stockService.RestoreAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(13, product!.Stock); // 10 + 3 (increased only once)
        Assert.False(updatedOrder!.StockReserved);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("No items to restore")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 5: Order status already Failed or Cancelled

    [Fact]
    public async Task ReserveAsync_OrderStatusFailed_SkipsReservation()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Failed);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product!.Stock); // Unchanged
        Assert.False(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Never);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("already handled")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ReserveAsync_OrderStatusCancelled_SkipsReservation()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Cancelled);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product!.Stock); // Unchanged
        Assert.False(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Never);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("already handled")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 6: Add stock to existing product

    [Fact]
    public async Task AddAsync_ExistingProduct_IncreasesStockByAmount()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);

        // Act
        await _stockService.AddAsync(1, 5, default);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        Assert.Equal(15, product!.Stock); // 10 + 5
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("added to stock")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 7: Unknown product ID

    [Fact]
    public async Task AddAsync_UnknownProductId_LogsErrorAndContinues()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);

        // Act
        await _stockService.AddAsync(999, 5, default);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        Assert.Equal(10, product!.Stock); // Unchanged
        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("not found")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 8: Amount of 0 or -5

    [Fact]
    public async Task AddAsync_AmountZero_LogsErrorAndStockUnchanged()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);

        // Act
        await _stockService.AddAsync(1, 0, default);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        Assert.Equal(10, product!.Stock); // Unchanged
        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Invalid amount")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task AddAsync_NegativeAmount_LogsErrorAndStockUnchanged()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);

        // Act
        await _stockService.AddAsync(1, -5, default);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        Assert.Equal(10, product!.Stock); // Unchanged
        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Invalid amount")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 9: Concurrency - renewal and order at same time

    [Fact]
    public async Task Concurrency_RenewalAndOrder_FinalStockIsSumOfBothChanges()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act - Run both operations concurrently
        var tasks = new[]
        {
            _stockService.ReserveAsync(1),
            _stockService.AddAsync(1, 5, default)
        };
        await Task.WhenAll(tasks);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        // Final stock should be 10 - 3 + 5 = 12, regardless of order
        Assert.Equal(12, product!.Stock);
    }

    #endregion

    #region Additional Test Scenarios

    #region Scenario 10: Order not found

    [Fact]
    public async Task ReserveAsync_OrderNotFound_LogsErrorAndReturns()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);

        // Act
        await _stockService.ReserveAsync(999);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        Assert.Equal(10, product!.Stock); // Unchanged
        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("not found")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Never);
    }

    #endregion

    #region Scenario 11: Payment is Failed or Cancelled

    [Fact]
    public async Task ReserveAsync_PaymentFailed_RollsBackReservation()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreatePaymentAsync(1, 1, PaymentStatus.Failed);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product!.Stock); // Should be unchanged due to rollback
        Assert.False(updatedOrder!.StockReserved);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("No longer active")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ReserveAsync_PaymentCancelled_RollsBackReservation()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreatePaymentAsync(1, 1, PaymentStatus.Cancelled);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product!.Stock); // Should be unchanged due to rollback
        Assert.False(updatedOrder!.StockReserved);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("No longer active")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 12: StockReserved flag already true

    [Fact]
    public async Task ReserveAsync_StockReservedAlreadyTrue_SkipsReservation()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product!.Stock); // Unchanged
        Assert.True(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Never);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("already handled")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 13: RestoreAsync for order without StockReserved flag

    [Fact]
    public async Task RestoreAsync_StockReservedFalse_LogsNoItemsToRestore()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: false);
        await CreateOrderItemAsync(1, 1, 3, 100);

        // Act
        await _stockService.RestoreAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(10, product!.Stock); // Unchanged
        Assert.False(updatedOrder!.StockReserved);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("No items to restore")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 14: Empty order (no items)

    [Fact]
    public async Task ReserveAsync_EmptyOrder_SetsFlagAndPublishesStockReserved()
    {
        // Arrange
        var order = await CreateOrderAsync(1, OrderStatus.Created);

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.True(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockReserved>()), Times.Once);
    }

    #endregion

    #region Scenario 15: Order becomes dead after stock reservation (protection layer 3)

    [Fact]
    public async Task ReserveAsync_OrderBecomesDeadAfterReservation_CallsRestoreAsync()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreatePaymentAsync(1, 1, PaymentStatus.Received);

        // Act - We'll manually mark the order as failed after the stock is reserved
        // This is a bit tricky to test without controlling the exact timing
        // For now, we'll just verify the behavior when the order is already dead
        await _stockService.ReserveAsync(1);

        // Manually mark payment as failed to test the restore
        var payment = await _dbContext.Payments.FindAsync(1);
        payment!.Status = PaymentStatus.Failed;
        await _dbContext.SaveChangesAsync();

        // Now call reserve again to trigger the dead check
        await _stockService.ReserveAsync(1);

        // Assert
        var product = await _dbContext.Products.FindAsync(1);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        // Stock should be restored (back to original)
        Assert.Equal(10, product!.Stock);
    }

    #endregion

    #region Scenario 16: Multiple items with mixed stock availability

    [Fact]
    public async Task ReserveAsync_MultipleItemsMixedStock_RollsBackOnFirstFailure()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        await CreateProductAsync(2, "Product 2", 5, 50);
        await CreateProductAsync(3, "Product 3", 2, 30); // Only 2 in stock
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreateOrderItemAsync(1, 2, 2, 50);
        await CreateOrderItemAsync(1, 3, 5, 30); // Requesting 5

        // Act
        await _stockService.ReserveAsync(1);

        // Assert
        var product1 = await _dbContext.Products.FindAsync(1);
        var product2 = await _dbContext.Products.FindAsync(2);
        var product3 = await _dbContext.Products.FindAsync(3);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        // All should be unchanged due to rollback
        Assert.Equal(10, product1!.Stock);
        Assert.Equal(5, product2!.Stock);
        Assert.Equal(2, product3!.Stock);
        Assert.False(updatedOrder!.StockReserved);
        _mockPublisher.Verify(p => p.PublishAsync(It.IsAny<StockFailed>()), Times.Once);
    }

    #endregion

    #region Scenario 17: RestoreAsync with multiple items

    [Fact]
    public async Task RestoreAsync_MultipleItems_RestoresAllItems()
    {
        // Arrange
        await CreateProductAsync(1, "Product 1", 10, 100);
        await CreateProductAsync(2, "Product 2", 5, 50);
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true);
        await CreateOrderItemAsync(1, 1, 3, 100);
        await CreateOrderItemAsync(1, 2, 2, 50);

        // Act
        await _stockService.RestoreAsync(1);

        // Assert
        var product1 = await _dbContext.Products.FindAsync(1);
        var product2 = await _dbContext.Products.FindAsync(2);
        var updatedOrder = await _dbContext.Orders.FindAsync(1);

        Assert.Equal(13, product1!.Stock); // 10 + 3
        Assert.Equal(7, product2!.Stock); // 5 + 2
        Assert.False(updatedOrder!.StockReserved);
    }

    #endregion

    #endregion
}
