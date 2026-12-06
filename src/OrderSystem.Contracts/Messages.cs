namespace OrderSystem.Contracts;

public record OrderItemMessage(int ProductId, int Amount);
public record OrderCreated
(
    Guid MessageId,
    int UserId,
    int PaymentId,
    int OrderId,
    DateTime CreatedAt,
    List<OrderItemMessage> Items
);

public record OrderCancelled
(
    Guid MessageId,
    int OrderId,
    int PaymentId,
    List<OrderItemMessage> Items
);

public record StockReserved
(
    Guid MessageId,
    int OrderId
);

public record StockFailed
(
    Guid MessageId,
    int OrderId,
    string Reason
);

public record PaymentConfirmed
(
    Guid MessageId,
    int OrderId,
    int PaymentId
);

public record PaymentFailed
(
    Guid MessageId,
    int PaymentId,
    int OrderId,
    string Reason
);

public record ProductRenewed
(
    Guid MessageId,
    int ProductId,
    int Amount
);