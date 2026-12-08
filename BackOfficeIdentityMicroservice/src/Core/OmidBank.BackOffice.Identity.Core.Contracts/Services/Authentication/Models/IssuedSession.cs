namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Models;

/// <summary>A new session id (opaque, random) and when it ends. Only its hash is stored.</summary>
public sealed record IssuedSession(string SessionId, DateTime ExpiresAt);
