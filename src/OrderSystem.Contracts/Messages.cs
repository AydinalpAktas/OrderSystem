namespace OrderSystem.Contracts;

public record OrderCreated
(
    int messageId,
    int userId,
    int paymentId,
    int orderId,
    DateTime createdAt
//List<OrderItem> items
);

public record OrderCancelled
(
    int messageId,
    int orderId,
    int paymentId
//List<OrderItem> items
);

public record StockReserved
(
    int messageId,
    int orderId
);

public record StockFailed
(
    int messageId,
    int orderId,
    string reason
);

public record PaymentConfirmed
(
    int messageId,
    int orderId,
    int paymentId
);

public record PaymentFailed
(
    int messageId,
    int paymentId,
    int orderId,
    string reason
);

public record ProductRenewed
(
    int messageId,
    int productId,
    int amount
);