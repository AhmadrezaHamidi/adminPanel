namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;

/// <summary>The signed-in admin and the permission keys their active roles grant (case-insensitive set).</summary>
public sealed record AccessActor(Guid Id, IReadOnlySet<string> Keys);
