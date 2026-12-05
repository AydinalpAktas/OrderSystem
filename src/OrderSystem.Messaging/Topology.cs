namespace OrderSystem.Messaging;

public static class Topology
{
    // Order Events
    // -----------------------------------------------------------
    // Order Exchange
    public const string OrderExchange = "order.events";

    // Order Keys
    public const string OrderCreatedKey = "order.created";
    public const string OrderCancelledKey = "order.cancelled";

    // Stock Keys
    public const string StockReservedKey = "stock.reserved";
    public const string StockFailedKey = "stock.failed";

    // Payment Keys
    public const string PaymentConfirmedKey = "payment.confirmed";
    public const string PaymentFailedKey = "payment.failed";

    // Queues (named as {consumer}.{message})
    public const string StockOrderCreatedQueue = "stock.order-created";
    public const string PaymentOrderCreatedQueue = "payment.order-created";

    public const string OrderStockReservedQueue = "order.stock-reserved";

    public const string OrderStockFailedQueue = "order.stock-failed";
    public const string PaymentStockFailedQueue = "payment.stock-failed";

    public const string OrderPaymentConfirmedQueue = "order.payment-confirmed";

    public const string OrderPaymentFailedQueue = "order.payment-failed";
    public const string StockPaymentFailedQueue = "stock.payment-failed";

    public const string PaymentOrderCancelledQueue = "payment.order-cancelled";
    public const string StockOrderCancelledQueue = "stock.order-cancelled";
    // -----------------------------------------------------------

    // Product Events
    // -----------------------------------------------------------
    // Product Exchange
    public const string ProductExchange = "product.events";

    // Stock Keys
    public const string ProductRenewedKey = "stock.renewed";

    // Queues (named as {consumer}.{message})
    public const string ProductRenewedQueue = "stock.stock-renewed";
    // -----------------------------------------------------------

}
