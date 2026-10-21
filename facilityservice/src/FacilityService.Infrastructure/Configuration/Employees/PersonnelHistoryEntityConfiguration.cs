using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityService.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityService.Infrastructure.Configuration.Employees;

public sealed class PersonnelHistoryEntityConfiguration : IEntityTypeConfiguration<PersonnelHistoryEntity>
{
    public void Configure(EntityTypeBuilder<PersonnelHistoryEntity> e)
    {
        e.ToTable("PersonnelHistory", Schema);
        e.Property(x => x.Reason).HasMaxLength(200);
        e.Property(x => x.Description).HasMaxLength(1000);
        RegistrarColumn(e.Property(x => x.By));
    }
}
