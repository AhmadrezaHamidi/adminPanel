using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;

public static class BusinessIdConfiguration
{
    public static void HasBusinessId<T>(this EntityTypeBuilder<T> builder)
        where T : class, IHasBusinessId
    {
        builder.Property(entity => entity.BusinessId).IsRequired();
        builder.HasIndex(entity => entity.BusinessId).IsUnique();
    }
}
