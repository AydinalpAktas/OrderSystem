using System;
using System.Collections.Generic;

namespace OrderSystem.Data.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public string CreditCardNo { get; set; } = null!;

    public virtual Order? Order { get; set; }
}
