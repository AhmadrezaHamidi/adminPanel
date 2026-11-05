using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Companies;

public sealed class MonthlyBalanceEntityConfiguration : IEntityTypeConfiguration<MonthlyBalanceEntity>
{
    public void Configure(EntityTypeBuilder<MonthlyBalanceEntity> e)
    {
        e.ToTable("MonthlyBalances", Schema);
        e.HasKey(x => new { x.CompanyId, x.Month });
        e.Property(x => x.Month).HasMaxLength(7).IsUnicode(false);
        RegistrarColumn(e.Property(x => x.EditedBy));
    }
}
