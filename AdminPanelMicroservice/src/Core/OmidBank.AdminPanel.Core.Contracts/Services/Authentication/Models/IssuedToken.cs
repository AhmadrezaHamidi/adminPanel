namespace OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Models;

public sealed record IssuedToken(string Token, DateTime ExpiresAt);
