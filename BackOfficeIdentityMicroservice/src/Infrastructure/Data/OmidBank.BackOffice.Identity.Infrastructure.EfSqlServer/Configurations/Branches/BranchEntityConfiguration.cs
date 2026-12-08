using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.AdminPanel.Core.Domain.Branches;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Branches;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Branches;

public sealed class BranchEntityConfiguration : IEntityTypeConfiguration<BranchEntity>
{
    public void Configure(EntityTypeBuilder<BranchEntity> builder)
    {
        builder.ToTable("Branch");
        builder.HasKey(e => e.Id);
        builder.HasBusinessId();
        // همان طول PanelUser.BranchCode (50) تا کد کاربر و کد شعبه یکی باشند.
        builder.Property(e => e.Code).IsRequired().HasMaxLength(BranchCode.MaxLength);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(Branch.TitleMaxLength);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.Code).IsUnique();
    }
}
