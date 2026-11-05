namespace OmidBank.Common.JwtHelper;

/// <summary>Claims of a register/init token (first item of <see cref="IJwtService.ValidateRegisterToken"/>).</summary>
public class RegisterTokenClaims
{
    public string MobileNumber { get; set; }
}
