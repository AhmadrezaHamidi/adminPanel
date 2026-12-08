using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.AdminPanel.Core.Domain.Applications;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Applications;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Applications;

public sealed class ApplicationEntityConfiguration : IEntityTypeConfiguration<ApplicationEntity>
{
    public void Configure(EntityTypeBuilder<ApplicationEntity> builder)
    {
        builder.ToTable("Application");
        builder.HasKey(e => e.Id);
        builder.HasBusinessId();
        builder.Property(e => e.ApplicationName).IsRequired().HasMaxLength(Application.NameMaxLength).IsUnicode(false);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(Application.TitleMaxLength);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.ApplicationName).IsUnique();
    }
}
