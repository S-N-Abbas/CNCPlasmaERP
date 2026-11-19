using CNCPlasmaERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CNCPlasmaERP.Data.Context.Configurations
{
    public class ExpenseCorrectionConfiguration : IEntityTypeConfiguration<ExpenseCorrection>
    {
        public void Configure(EntityTypeBuilder<ExpenseCorrection> builder)
        {
            builder.ToTable("ExpenseCorrections");
            builder.Property(c => c.PreviousAmount).HasPrecision(18, 2);
            builder.Property(c => c.NewAmount).HasPrecision(18, 2);
            builder.Property(c => c.Reason).IsRequired().HasMaxLength(500);
            builder.HasOne(c => c.Expense).WithMany(e => e.Corrections).HasForeignKey(c => c.ExpenseId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.ChangedByUser).WithMany().HasForeignKey(c => c.ChangedByUserId).OnDelete(DeleteBehavior.SetNull);
            builder.HasIndex(c => new { c.ExpenseId, c.ChangedAt });
        }
    }
}
