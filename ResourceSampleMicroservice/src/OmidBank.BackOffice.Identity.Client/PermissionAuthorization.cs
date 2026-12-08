using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// سیاست «perm:{key}» بدون ثبت تک‌تک: endpoint فقط می‌نویسد <c>.RequirePermission("facility.reports.read")</c>.
/// کاربری که باید رمزش را عوض کند (MustChangePassword) به هیچ کلیدی دسترسی ندارد (WSTG-AUTH-03).
/// </summary>
public sealed class PermissionRequirement(string key) : IAuthorizationRequirement
{
    public string Key { get; } = key;
}

public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var user = context.User;
        if (!user.HasClaim(PanelClaimTypes.MustChangePassword, "true") &&
            user.HasClaim(PanelClaimTypes.Permission, requirement.Key))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public const string Prefix = "perm:";

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(Prefix, StringComparison.Ordinal))
            return await base.GetPolicyAsync(policyName);

        return new AuthorizationPolicyBuilder(BackOfficeIdentityAuthenticationHandler.SchemeName)
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(policyName[Prefix.Length..]))
            .Build();
    }
}

public static class PermissionEndpointExtensions
{
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string key)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(PermissionPolicyProvider.Prefix + key);
}

/// <summary>خواندن اطلاعات پنل از کاربر جاری در Endpointها.</summary>
public static class PanelUserExtensions
{
    public static Guid PanelUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(PanelClaimTypes.UserId) ?? throw new InvalidOperationException("No panel user."));

    public static PanelScope PanelScopeType(this ClaimsPrincipal user) =>
        Enum.Parse<PanelScope>(user.FindFirstValue(PanelClaimTypes.ScopeType) ?? nameof(PanelScope.Global));

    public static string? PanelScopeId(this ClaimsPrincipal user) => user.FindFirstValue(PanelClaimTypes.ScopeId);
}
