using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers.MappingProfile;

public static class PanelUserEntityProfile
{
    public static PanelUser ToDomain(PanelUserEntity entity) =>
        PanelUser.Reconstitute(
            entity.BusinessId,
            UserName.Reconstitute(entity.UserName),
            entity.FullName,
            NationalCode.Reconstitute(entity.NationalCode),
            Msisdn.Reconstitute(entity.Mobile),
            entity.Email is null ? null : Email.Reconstitute(entity.Email),
            entity.UserCode,
            entity.BranchCode is null ? null : BranchCode.Reconstitute(entity.BranchCode),
            entity.BranchName,
            entity.CompanyId is null ? null : CompanyId.Reconstitute(entity.CompanyId),
            PasswordHash.Of(entity.PasswordHash),
            entity.MustChangePassword,
            entity.PasswordChangedAt,
            entity.LastLoginAt,
            (EPanelUserStatus)entity.Status,
            entity.CreatedAt,
            entity.ModifiedAt,
            entity.Roles.Select(role => PanelUserRole.Reconstitute(role.Id, role.RoleId, (ERoleKind)role.RoleKind, role.ValidUntil)),
            entity.PasswordHistory.OrderBy(row => row.Position).Select(row => PasswordHash.Of(row.PasswordHash)),
            entity.ApplicationId,
            entity.TemporaryPasswordExpiresAt,
            entity.IdentityChangedAt,
            entity.IdentityChangedBy);

    public static PanelUserEntity ToEntity(PanelUser model)
    {
        var entity = new PanelUserEntity { BusinessId = model.Id };
        Apply(entity, model);
        return entity;
    }

    /// <summary>Memberships are matched by role, the identity of a membership inside its user.</summary>
    public static void Apply(PanelUserEntity entity, PanelUser model)
    {
        entity.BusinessId = model.Id;
        entity.UserName = model.UserName.Value;
        entity.NormalizedUserName = model.UserName.Normalized;
        entity.FullName = model.FullName;
        entity.NationalCode = model.NationalCode.Value;
        entity.Mobile = model.Mobile.Value;
        entity.Email = model.Email?.Value;
        entity.UserCode = model.UserCode;
        entity.BranchCode = model.BranchCode?.Value;
        entity.BranchName = model.BranchName;
        entity.CompanyId = model.CompanyId?.Value;
        entity.PasswordHash = model.PasswordHash.Value;
        entity.MustChangePassword = model.MustChangePassword;
        entity.PasswordChangedAt = model.PasswordChangedAt;
        entity.TemporaryPasswordExpiresAt = model.TemporaryPasswordExpiresAt;
        entity.IdentityChangedAt = model.IdentityChangedAt;
        entity.IdentityChangedBy = model.IdentityChangedBy;
        entity.LastLoginAt = model.LastLoginAt;
        entity.Status = (int)model.Status;
        entity.ApplicationId = model.ApplicationId;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;

        entity.Roles.RemoveAll(row => model.Roles.All(current => current.RoleId != row.RoleId));
        foreach (var row in entity.Roles)
            row.ValidUntil = model.Roles.First(current => current.RoleId == row.RoleId).ValidUntil;
        foreach (var membership in model.Roles.Where(current => entity.Roles.All(row => row.RoleId != current.RoleId)))
            entity.Roles.Add(new PanelUserRoleEntity
            {
                RoleId = membership.RoleId, RoleKind = (int)membership.RoleKind, ValidUntil = membership.ValidUntil
            });

        // Password history: row i holds the i-th most recent previous hash.
        var rows = entity.PasswordHistory.OrderBy(row => row.Position).ToList();
        for (var i = 0; i < model.PasswordHistory.Count; i++)
        {
            if (i < rows.Count)
                rows[i].PasswordHash = model.PasswordHistory[i].Value;
            else
                entity.PasswordHistory.Add(new PanelUserPasswordHistoryEntity { Position = i, PasswordHash = model.PasswordHistory[i].Value });
        }
        foreach (var extra in rows.Skip(model.PasswordHistory.Count))
            entity.PasswordHistory.Remove(extra);
    }
}
