using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Employees;

public sealed class PersonnelImportBatchEntityConfiguration : IEntityTypeConfiguration<PersonnelImportBatchEntity>
{
    public void Configure(EntityTypeBuilder<PersonnelImportBatchEntity> e)
    {
        e.ToTable("PersonnelImports", Schema);
        e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        e.Property(x => x.ErrorsJson).IsRequired();
        RegistrarColumn(e.Property(x => x.Registrar));
        e.HasOne<CompanyEntity>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}
