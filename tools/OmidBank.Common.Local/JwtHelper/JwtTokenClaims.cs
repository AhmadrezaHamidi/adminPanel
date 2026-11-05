namespace OmidBank.Common.JwtHelper;

/// <summary>Claims of a panel token (third item of <see cref="IJwtService.ValidateToken"/>).</summary>
public class JwtTokenClaims
{
    public long UserId { get; set; }
    public string UserName { get; set; }
    public string RoleIds { get; set; }
    public string RoleTitles { get; set; }
    public string Menus { get; set; }
}
