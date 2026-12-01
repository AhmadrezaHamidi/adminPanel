using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Approvals;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Approvals;

public sealed class ApprovalRequestEntityConfiguration : IEntityTypeConfiguration<ApprovalRequestEntity>
{
    public void Configure(EntityTypeBuilder<ApprovalRequestEntity> builder)
    {
        builder.ToTable("ApprovalRequest");
        builder.HasKey(e => e.Id);
        builder.HasBusinessId();
        builder.Property(e => e.Operation).IsRequired().HasMaxLength(ApprovalRequest.OperationMaxLength);
        builder.Property(e => e.Payload).HasMaxLength(ApprovalRequest.PayloadMaxLength);
        builder.Property(e => e.DecisionReason).HasMaxLength(ApprovalRequest.ReasonMaxLength);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => new { e.Status, e.ExpiresAt });
    }
}
