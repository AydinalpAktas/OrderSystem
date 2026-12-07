using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using OrderSystem.Contracts;
using OrderSystem.Data.Models;
using OrderSystem.Messaging;
using OrderSystem.Messaging.BackgroundServices.OrderConsumers;
using OrderSystem.Messaging.BackgroundServices.StockConsumers;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace OrderSystem.Tests;

public class OrderServiceUnitTest : IDisposable
{
    private readonly TestDbContext _dbContext;
    private readonly Mock<IMessagePublisher> _mockPublisher;
    private readonly Mock<ILogger<StockService>> _mockLogger;
    private readonly OrderService _orderService;

    public OrderServiceUnitTest()
    {
        var options = new DbContextOptionsBuilder<OnlineOrderDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new TestDbContext(options);
        _mockPublisher = new Mock<IMessagePublisher>();
        _mockLogger = new Mock<ILogger<StockService>>();
        _orderService = new OrderService(_mockPublisher.Object, _dbContext, _mockLogger.Object);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    private async Task<Order> CreateOrderAsync(int orderId, OrderStatus status, bool stockReserved = false, bool paymentConfirmed = false, string? failureReason = null)
    {
        var order = new Order
        {
            OrderId = orderId,
            Status = status,
            StockReserved = stockReserved,
            PaymentConfirmed = paymentConfirmed,
            FailureReason = failureReason,
            Address = "Test Address",
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        return order;
    }

    private async Task<User> CreateUserAsync(int userId, string email, string password, string userName, string role = "Customer")
    {
        var user = new User
        {
            UserId = userId,
            Email = email,
            Password = password,
            UserName = userName,
            Role = role
        };
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();
        return user;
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

    #region Scenario 1: Only the stock message arrives

    [Fact]
    public async Task ConfirmAsync_OnlyStockReserved_OrderStaysCreated()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true, paymentConfirmed: false);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Created, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 2: Both messages arrive, in either order

    [Fact]
    public async Task ConfirmAsync_BothMessagesArrive_OrderBecomesConfirmed()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true, paymentConfirmed: true);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Confirmed, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 3: The same message delivered twice

    [Fact]
    public async Task ConfirmAsync_SameMessageDeliveredTwice_NothingChangesSecondTime()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true, paymentConfirmed: true);

        // Act
        await _orderService.ConfirmAsync(1);
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Confirmed, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 4: A Failed or Cancelled order receives a success message

    [Fact]
    public async Task ConfirmAsync_FailedOrderReceivesSuccessMessage_StatusDoesntChange()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Failed, stockReserved: true, paymentConfirmed: true);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConfirmAsync_CancelledOrderReceivesSuccessMessage_StatusDoesntChange()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Cancelled, stockReserved: true, paymentConfirmed: true);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Cancelled, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 5: FailAsync called twice with different reasons

    [Fact]
    public async Task FailAsync_CalledTwiceWithDifferentReasons_OnlyFirstReasonStored()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created);

        // Act
        await _orderService.FailAsync(1, "First reason", default);
        await _orderService.FailAsync(1, "Second reason", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal("First reason", updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 6: Stock reserved, then FailAsync called (payment failed)

    [Fact]
    public async Task FailAsync_StockReservedThenPaymentFailed_OrderBecomesFailedWithReason()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true);

        // Act
        await _orderService.FailAsync(1, "Payment failed", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal("Payment failed", updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 7: Payment confirmed, then FailAsync (stock failed)

    [Fact]
    public async Task FailAsync_PaymentConfirmedThenStockFailed_OrderBecomesFailedWithReason()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, paymentConfirmed: true);

        // Act
        await _orderService.FailAsync(1, "Stock failed", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal("Stock failed", updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 8: FailAsync twice with different reasons (duplicate of scenario 5)

    [Fact]
    public async Task FailAsync_TwiceWithDifferentReasons_FirstReasonStays()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created);

        // Act
        await _orderService.FailAsync(1, "Reason 1", default);
        await _orderService.FailAsync(1, "Reason 2", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal("Reason 1", updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 9: An order that is Confirmed or Cancelled

    [Fact]
    public async Task FailAsync_ConfirmedOrder_NothingChangesNoErrorLogged()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Confirmed);

        // Act
        await _orderService.FailAsync(1, "New failure", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Confirmed, updatedOrder!.Status);
        Assert.Null(updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task FailAsync_CancelledOrder_NothingChangesNoErrorLogged()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Cancelled);

        // Act
        await _orderService.FailAsync(1, "New failure", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Cancelled, updatedOrder!.Status);
        Assert.Null(updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 10: An unknown order ID

    [Fact]
    public async Task ConfirmAsync_UnknownOrderId_LogsNotFoundAndDoesntThrow()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");

        // Act
        await _orderService.ConfirmAsync(999);

        // Assert
        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task FailAsync_UnknownOrderId_LogsNotFoundAndDoesntThrow()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");

        // Act
        await _orderService.FailAsync(999, "Test failure", default);

        // Assert
        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Additional Test Scenarios

    #region Scenario 11: Only payment confirmed

    [Fact]
    public async Task ConfirmAsync_OnlyPaymentConfirmed_OrderStaysCreated()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: false, paymentConfirmed: true);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Created, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 12: Neither stock nor payment confirmed

    [Fact]
    public async Task ConfirmAsync_NeitherStockNorPaymentConfirmed_OrderStaysCreated()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: false, paymentConfirmed: false);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Created, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 13: Order already Completed

    [Fact]
    public async Task ConfirmAsync_OrderAlreadyCompleted_StatusDoesntChange()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Completed, stockReserved: true, paymentConfirmed: true);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Completed, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 14: FailAsync on already Failed order

    [Fact]
    public async Task FailAsync_AlreadyFailedOrder_NothingChanges()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Failed, failureReason: "Original reason");

        // Act
        await _orderService.FailAsync(1, "New reason", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal("Original reason", updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 15: FailAsync with empty reason

    [Fact]
    public async Task FailAsync_EmptyReason_OrderFailsWithEmptyReason()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created);

        // Act
        await _orderService.FailAsync(1, "", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal("", updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 16: ConfirmAsync after FailAsync

    [Fact]
    public async Task ConfirmAsync_AfterFailAsync_OrderStaysFailed()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true, paymentConfirmed: true);
        await _orderService.FailAsync(1, "Test failure", default);

        // Act
        await _orderService.ConfirmAsync(1);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 17: FailAsync after ConfirmAsync

    [Fact]
    public async Task FailAsync_AfterConfirmAsync_OrderStaysConfirmed()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true, paymentConfirmed: true);
        await _orderService.ConfirmAsync(1);

        // Act
        await _orderService.FailAsync(1, "Test failure", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Confirmed, updatedOrder!.Status);
        Assert.Null(updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 18: Concurrent ConfirmAsync calls

    [Fact]
    public async Task ConfirmAsync_ConcurrentCalls_OrderConfirmedOnlyOnce()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created, stockReserved: true, paymentConfirmed: true);

        // Act
        var tasks = new[]
        {
            _orderService.ConfirmAsync(1),
            _orderService.ConfirmAsync(1)
        };
        await Task.WhenAll(tasks);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Confirmed, updatedOrder!.Status);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 19: Order Completed then FailAsync

    [Fact]
    public async Task FailAsync_OrderCompleted_NothingChanges()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Completed);

        // Act
        await _orderService.FailAsync(1, "Test failure", default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Completed, updatedOrder!.Status);
        Assert.Null(updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Scenario 20: FailAsync with long reason

    [Fact]
    public async Task FailAsync_LongReason_OrderFailsWithLongReason()
    {
        // Arrange
        await CreateUserAsync(1, "test@example.com", "password", "testuser");
        var order = await CreateOrderAsync(1, OrderStatus.Created);
        var longReason = new string('A', 500);

        // Act
        await _orderService.FailAsync(1, longReason, default);

        // Assert
        var updatedOrder = await _dbContext.Orders.FindAsync(1);
        Assert.Equal(OrderStatus.Failed, updatedOrder!.Status);
        Assert.Equal(longReason, updatedOrder.FailureReason);
        _mockLogger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #endregion
}
