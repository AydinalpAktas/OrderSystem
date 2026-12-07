using OrderSystem.Contracts;

namespace OrderSystem.Data.Models;

// Value converters for the Status columns (stored as nvarchar, mapped to Contracts records)
public partial class OnlineOrderDbContext
{
    private static string OrderStatusToString(OrderStatus status) => status.Name;

    private static OrderStatus StringToOrderStatus(string status) => status switch
    {
        "Cancelled" => OrderStatus.Cancelled,
        "Failed" => OrderStatus.Failed,
        "Confirmed" => OrderStatus.Confirmed,
        "Completed" => OrderStatus.Completed,
        _ => OrderStatus.Created
    };

    private static string PaymentStatusToString(PaymentStatus status) => status.Name;

    private static PaymentStatus StringToPaymentStatus(string status) => status switch
    {
        "Cancelled" => PaymentStatus.Cancelled,
        "Failed" => PaymentStatus.Failed,
        "Confirmed" => PaymentStatus.Confirmed,
        "Refunded" => PaymentStatus.Refunded,
        _ => PaymentStatus.Received
    };
}
