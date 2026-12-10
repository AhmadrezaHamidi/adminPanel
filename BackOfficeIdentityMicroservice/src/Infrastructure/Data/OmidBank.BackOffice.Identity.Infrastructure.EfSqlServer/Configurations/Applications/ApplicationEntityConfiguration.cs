using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Core.Domain.Applications;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Applications;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Applications;

public sealed class ApplicationEntityConfiguration : IEntityTypeConfiguration<ApplicationEntity>
{
    public void Configure(EntityTypeBuilder<ApplicationEntity> builder)
    {
        builder.ToTable("Application");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.ApplicationName).IsRequired().HasMaxLength(Application.NameMaxLength).IsUnicode(false);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(Application.TitleMaxLength);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.ApplicationName).IsUnique();
    }
}
