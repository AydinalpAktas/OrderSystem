using OrderSystem.Data.Models;

namespace OrderSystem.Api.Controllers;

//helper for status
public static class OrderStatusMapper
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Created", "Cancelled", "Failed", "Confirmed", "Completed"
    };

    public static string Derive(Order order)
    {
        if (order.FailureReason != null)
        {
            return order.FailureReason.StartsWith("Cancelled", StringComparison.OrdinalIgnoreCase)
                ? "Cancelled"
                : "Failed";
        }

        if (order.PaymentConfirmed && order.StockReserved)
            return "Completed";

        if (order.PaymentConfirmed || order.StockReserved)
            return "Confirmed";

        return "Created";
    }

    public static string Normalize(string status)
    {
        var match = ValidStatuses.FirstOrDefault(s =>
            string.Equals(s, status, StringComparison.OrdinalIgnoreCase));

        return match ?? throw new ArgumentException($"Unknown order status: {status}");
    }
}
