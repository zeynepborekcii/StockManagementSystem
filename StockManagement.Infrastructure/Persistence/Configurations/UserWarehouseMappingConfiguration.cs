using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockManagement.Domain.Entities.Security;
using StockManagement.Domain.Enums;

namespace StockManagement.Infrastructure.Persistence.Configurations;

public sealed class UserWarehouseMappingConfiguration : IEntityTypeConfiguration<UserWarehouseMapping>
{
    public void Configure(EntityTypeBuilder<UserWarehouseMapping> builder)
    {
        builder.ToTable("UserWarehouseMappings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AccessLevel)
            .HasConversion<int>()
            .HasDefaultValue(UserWarehouseAccessLevel.Viewer);

        builder.Property(x => x.IsDefault)
            .HasDefaultValue(false);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedOnUtc)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(x => x.User)
            .WithMany(x => x.UserWarehouseMappings)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Warehouse)
            .WithMany(x => x.UserWarehouseMappings)
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.UserId, x.WarehouseId })
            .IsUnique();
    }
}
