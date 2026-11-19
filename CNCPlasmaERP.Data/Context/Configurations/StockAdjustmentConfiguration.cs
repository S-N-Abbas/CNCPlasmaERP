using CNCPlasmaERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CNCPlasmaERP.Data.Context.Configurations
{
    public class StockAdjustmentConfiguration : IEntityTypeConfiguration<StockAdjustment>
    {
        public void Configure(EntityTypeBuilder<StockAdjustment> builder)
        {
            builder.ToTable("StockAdjustments");
            builder.Property(a => a.PreviousStockKg).HasPrecision(18, 3);
            builder.Property(a => a.NewStockKg).HasPrecision(18, 3);
            builder.Property(a => a.Reason).HasMaxLength(500).IsRequired();
            builder.HasOne(a => a.Material).WithMany().HasForeignKey(a => a.MaterialId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(a => a.CreatedByUser).WithMany().HasForeignKey(a => a.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
            builder.HasIndex(a => a.AdjustmentDate);
        }
    }
}
