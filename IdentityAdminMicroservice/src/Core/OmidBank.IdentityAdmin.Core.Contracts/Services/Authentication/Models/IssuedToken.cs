namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Models;

public sealed record IssuedToken(string Token, DateTime ExpiresAt);
