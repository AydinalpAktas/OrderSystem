using System.IO.Pipes;

namespace OrderSystem.Contracts;

public sealed record PaymentStatus(string Name, string Description)
{
    public static PaymentStatus Received { get; } = new("Received", "Payment request has been received");
    public static PaymentStatus Cancelled { get; } = new("Cancelled", "Order have been cancelled or stock has failed");
    public static PaymentStatus Failed { get; } = new("Failed", "creditCardNo rejected");
    public static PaymentStatus Confirmed { get; } = new("Confirmed", "Payment have been confirmed");
    public static PaymentStatus Refunded { get; } = new("Refunded", "Order have been cancelled or stock has failed and the money have been refunded");
}