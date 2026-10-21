using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Companies;

public sealed class CompanyPlanEntityConfiguration : IEntityTypeConfiguration<CompanyPlanEntity>
{
    public void Configure(EntityTypeBuilder<CompanyPlanEntity> e)
    {
        e.ToTable("CompanyPlans", Schema);
        e.HasKey(x => new { x.CompanyId, x.PlanId });
        e.HasOne<SchemePlanEntity>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
    }
}
