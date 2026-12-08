namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

/// <summary><see cref="Image"/> is a PNG (serialized as base64).</summary>
public sealed record CaptchaResponse(Guid Token, byte[] Image);
