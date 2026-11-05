using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.BasicInfo;

public sealed class SchemeEntityConfiguration : IEntityTypeConfiguration<SchemeEntity>
{
    public void Configure(EntityTypeBuilder<SchemeEntity> e)
    {
        e.ToTable("Schemes", Schema);
        e.Property(x => x.Code).HasMaxLength(30).IsRequired();
        e.Property(x => x.Title).HasMaxLength(100).IsRequired();
        e.HasIndex(x => x.Code).IsUnique();
    }
}
