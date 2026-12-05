namespace OrderSystem.Contracts;

public sealed record UserRole(string Name)
{
    public static UserRole Customer { get; } = new("Customer");
    public static UserRole Admin { get; } = new("Admin");
}