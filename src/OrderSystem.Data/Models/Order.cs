using System;
using System.Collections.Generic;
using OrderSystem.Contracts;

namespace OrderSystem.Data.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public bool PaymentConfirmed { get; set; }

    public decimal? TotalCost { get; set; }

    public string? FailureReason { get; set; }

    public string Address { get; set; } = null!;

    public bool StockReserved { get; set; }

    public int PaymentId { get; set; }

    public int UserId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Created;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Payment Payment { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
