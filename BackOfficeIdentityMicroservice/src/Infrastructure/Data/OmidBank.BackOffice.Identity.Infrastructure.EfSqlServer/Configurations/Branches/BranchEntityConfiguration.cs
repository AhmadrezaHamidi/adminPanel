using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Core.Domain.Branches;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Branches;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Branches;

public sealed class BranchEntityConfiguration : IEntityTypeConfiguration<BranchEntity>
{
    public void Configure(EntityTypeBuilder<BranchEntity> builder)
    {
        builder.ToTable("Branch");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        // همان طول PanelUser.BranchCode (50) تا کد کاربر و کد شعبه یکی باشند.
        builder.Property(e => e.Code).IsRequired().HasMaxLength(BranchCode.MaxLength);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(Branch.TitleMaxLength);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.Code).IsUnique();
    }
}
