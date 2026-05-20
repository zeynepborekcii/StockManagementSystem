using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Enums;

namespace StockManagement.Infrastructure.Persistence.Configurations;

public sealed class ReplenishmentRequestConfiguration : IEntityTypeConfiguration<ReplenishmentRequest>
{
    public void Configure(EntityTypeBuilder<ReplenishmentRequest> builder)
    {
        builder.ToTable("ReplenishmentRequests");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.RequestedQuantity)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .HasDefaultValue(ReplenishmentRequestStatus.PendingApproval);

        builder.Property(x => x.Note)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedOnUtc)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(x => x.Product)
            .WithMany(x => x.ReplenishmentRequests)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TargetWarehouse)
            .WithMany(x => x.TargetReplenishmentRequests)
            .HasForeignKey(x => x.TargetWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SourceWarehouse)
            .WithMany(x => x.SourceReplenishmentRequests)
            .HasForeignKey(x => x.SourceWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supplier)
            .WithMany(x => x.ReplenishmentRequests)
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.RequestedByUser)
            .WithMany(x => x.ReplenishmentRequests)
            .HasForeignKey(x => x.RequestedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.ApprovedByUser)
            .WithMany(x => x.ApprovedReplenishmentRequests)
            .HasForeignKey(x => x.ApprovedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.TargetWarehouseId, x.Status });
        builder.HasIndex(x => x.RequestedOnUtc);
    }
}
