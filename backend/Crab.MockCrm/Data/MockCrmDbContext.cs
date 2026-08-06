using Crab.MockCrm.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crab.MockCrm.Data;

public sealed class MockCrmDbContext(DbContextOptions<MockCrmDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<ProductHolding> ProductHoldings => Set<ProductHolding>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(customer => customer.Id);
            entity.Property(customer => customer.FullName).IsRequired().HasMaxLength(200);
            entity.Property(customer => customer.Segment).IsRequired().HasMaxLength(50);
            entity.Property(customer => customer.MaskedEmail).HasMaxLength(200);
            entity.Property(customer => customer.MaskedPhone).HasMaxLength(50);
            entity.Property(customer => customer.AssignedRmId).IsRequired().HasMaxLength(50);
            entity.HasIndex(customer => customer.FullName);
            entity.HasMany(customer => customer.ProductHoldings)
                .WithOne(holding => holding.Customer)
                .HasForeignKey(holding => holding.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProductHolding>(entity =>
        {
            entity.HasKey(holding => holding.Id);
            entity.Property(holding => holding.CustomerId).IsRequired();
            entity.Property(holding => holding.ProductCode).IsRequired().HasMaxLength(50);
            entity.Property(holding => holding.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(holding => holding.ProductType).IsRequired().HasMaxLength(50);
            entity.Property(holding => holding.Status).IsRequired().HasMaxLength(30);
            entity.HasIndex(holding => holding.CustomerId);
            entity.HasIndex(holding => holding.MaturityDate);
            entity.HasIndex(holding => holding.Status);
        });
    }
}
