using Crab.MockCrm.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crab.MockCrm.Data;

public sealed class MockCrmDbContext(DbContextOptions<MockCrmDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<ProductHolding> ProductHoldings => Set<ProductHolding>();

    public DbSet<Interaction> Interactions => Set<Interaction>();

    public DbSet<Opportunity> Opportunities => Set<Opportunity>();

    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<CampaignCustomer> CampaignCustomers => Set<CampaignCustomer>();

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
            entity.HasMany(customer => customer.Interactions)
                .WithOne(interaction => interaction.Customer)
                .HasForeignKey(interaction => interaction.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(customer => customer.Opportunities)
                .WithOne(opportunity => opportunity.Customer)
                .HasForeignKey(opportunity => opportunity.CustomerId)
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

        modelBuilder.Entity<Interaction>(entity =>
        {
            entity.HasKey(interaction => interaction.Id);
            entity.Property(interaction => interaction.CustomerId).IsRequired();
            entity.Property(interaction => interaction.Channel).IsRequired().HasMaxLength(30);
            entity.Property(interaction => interaction.Subject).IsRequired().HasMaxLength(200);
            entity.Property(interaction => interaction.Summary).IsRequired().HasMaxLength(1000);
            entity.Property(interaction => interaction.Outcome).IsRequired().HasMaxLength(200);
            entity.HasIndex(interaction => interaction.CustomerId);
            entity.HasIndex(interaction => interaction.OccurredAt);
        });

        modelBuilder.Entity<Opportunity>(entity =>
        {
            entity.HasKey(opportunity => opportunity.Id);
            entity.Property(opportunity => opportunity.CustomerId).IsRequired();
            entity.Property(opportunity => opportunity.Title).IsRequired().HasMaxLength(200);
            entity.Property(opportunity => opportunity.ProductType).IsRequired().HasMaxLength(50);
            entity.Property(opportunity => opportunity.Stage).IsRequired().HasMaxLength(50);
            entity.Property(opportunity => opportunity.CurrencyCode).IsRequired().HasMaxLength(10);
            entity.Property(opportunity => opportunity.NextStep).IsRequired().HasMaxLength(300);
            entity.HasIndex(opportunity => opportunity.CustomerId);
            entity.HasIndex(opportunity => opportunity.ExpectedCloseDate);
            entity.HasIndex(opportunity => opportunity.Stage);
        });

        modelBuilder.Entity<Campaign>(entity =>
        {
            entity.HasKey(campaign => campaign.Id);
            entity.Property(campaign => campaign.Name).IsRequired().HasMaxLength(200);
            entity.Property(campaign => campaign.Objective).IsRequired().HasMaxLength(1000);
            entity.Property(campaign => campaign.Status).IsRequired().HasMaxLength(30);
            entity.Property(campaign => campaign.ProductCode).HasMaxLength(50);
            entity.HasIndex(campaign => campaign.Status);
            entity.HasIndex(campaign => campaign.StartDate);
        });

        modelBuilder.Entity<CampaignCustomer>(entity =>
        {
            entity.HasKey(link => new { link.CampaignId, link.CustomerId });
            entity.HasOne(link => link.Campaign)
                .WithMany(campaign => campaign.Customers)
                .HasForeignKey(link => link.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(link => link.Customer)
                .WithMany(customer => customer.Campaigns)
                .HasForeignKey(link => link.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(link => link.CustomerId);
        });
    }
}
