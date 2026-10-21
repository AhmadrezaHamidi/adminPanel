using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityService.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityService.Infrastructure.Configuration.Common;

public sealed class StoredFileEntityConfiguration : IEntityTypeConfiguration<StoredFileEntity>
{
    public void Configure(EntityTypeBuilder<StoredFileEntity> e)
    {
        e.ToTable("Files", Schema);
        e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        e.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        e.Property(x => x.StorageKey).HasMaxLength(300).IsRequired();
        e.Property(x => x.UploadedBy).HasMaxLength(150).IsRequired();
    }
}
