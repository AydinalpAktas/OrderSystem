using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using OrderSystem.Contracts;

namespace OrderSystem.Data.Models;

public partial class OnlineOrderDbContext : DbContext
{
    public OnlineOrderDbContext()
    {
    }

    public OnlineOrderDbContext(DbContextOptions<OnlineOrderDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=OnlineOrder;Username=postgres;Password=postgres123");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().Ignore(e => e.Status);
        modelBuilder.Entity<Payment>().Ignore(e => e.Status);

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__Orders__0809335DDF109DCB");

            entity.HasIndex(e => e.PaymentId, "uc_paymnetId").IsUnique();

            entity.Property(e => e.OrderId).HasColumnName("orderId");
            entity.Property(e => e.Address)
                .HasMaxLength(500)
                .HasColumnName("address");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("datetime")
                .HasColumnName("createdAt");
            entity.Property(e => e.FailureReason)
                .HasMaxLength(500)
                .HasColumnName("failureReason");
            entity.Property(e => e.PaymentConfirmed).HasColumnName("paymentConfirmed");
            entity.Property(e => e.PaymentId).HasColumnName("paymentId");
            entity.Property(e => e.TotalCost)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("totalCost");
            entity.Property(e => e.UserId).HasColumnName("userId");
            entity.Property(e => e.Status)
                .HasColumnName("Status")
                .HasMaxLength(20)
                .HasConversion(v => OrderStatusToString(v), v => StringToOrderStatus(v));

            entity.HasOne(d => d.Payment).WithOne(p => p.Order)
                .HasForeignKey<Order>(d => d.PaymentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_paymentId");

            entity.HasOne(d => d.User).WithMany(p => p.Orders)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_userID");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => new { e.OrderId, e.ProductId }).HasName("PK__OrderIte__08D097A3AC9D7A7D");

            entity.Property(e => e.Amount).HasColumnName("amount");
            entity.Property(e => e.UnitPrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("unitPrice");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__OrderItem__Order__5AEE82B9");

            entity.HasOne(d => d.Product).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__OrderItem__Produ__5BE2A6F2");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PK__Payments__A0D9EFC63135B5AF");

            entity.Property(e => e.PaymentId).HasColumnName("paymentId");
            entity.Property(e => e.CreditCardNo)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("creditCardNo");
            entity.Property(e => e.Status)
                .HasColumnName("Status")
                .HasMaxLength(20)
                .HasConversion(v => PaymentStatusToString(v), v => StringToPaymentStatus(v));
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.ProductId).HasName("PK__Products__2D10D16AD6EAA6C6");

            entity.Property(e => e.ProductId).HasColumnName("productId");
            entity.Property(e => e.CurrentPrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("currentPrice");
            entity.Property(e => e.ProductName)
                .HasMaxLength(150)
                .HasColumnName("productName");
            entity.Property(e => e.Stock).HasColumnName("stock");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__CB9A1CFF709D76E4");

            entity.HasIndex(e => e.Email, "UQ__Users__AB6E6164169F99A8").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("userId");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.Password)
                .HasMaxLength(255)
                .HasColumnName("password");
            entity.Property(e => e.Role).HasMaxLength(50);
            entity.Property(e => e.UserName)
                .HasMaxLength(255)
                .HasColumnName("userName");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
