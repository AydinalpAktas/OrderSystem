namespace OrderSystem.Contracts;

public sealed record OrderStatus(string Name, string Description)
{
    public static OrderStatus Created { get; } = new("Created", "New order has been created");
    public static OrderStatus Cancelled { get; } = new("Cancelled", "Order have cancelled by user");
    public static OrderStatus Failed { get; } = new("Failed", "Order have failed due to stock or payment failures");
    public static OrderStatus Confirmed { get; } = new("Confirmed", "Order is in the process of completion");
    public static OrderStatus Completed { get; } = new("Completed", "Order have been completed");
}