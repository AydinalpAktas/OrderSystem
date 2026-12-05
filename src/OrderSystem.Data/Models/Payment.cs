using System;
using System.Collections.Generic;
using OrderSystem.Contracts;

namespace OrderSystem.Data.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public string CreditCardNo { get; set; } = null!;

    public PaymentStatus Status { get; set; } = PaymentStatus.Received;

    public virtual Order? Order { get; set; }
}
