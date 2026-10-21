using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Loans;

public sealed class LoanRequestHistoryEntityConfiguration : IEntityTypeConfiguration<LoanRequestHistoryEntity>
{
    public void Configure(EntityTypeBuilder<LoanRequestHistoryEntity> e)
    {
        e.ToTable("LoanRequestHistory", Schema);
        e.Property(x => x.Reason).HasMaxLength(200);
        e.Property(x => x.Description).HasMaxLength(1000);
        RegistrarColumn(e.Property(x => x.By));
    }
}
