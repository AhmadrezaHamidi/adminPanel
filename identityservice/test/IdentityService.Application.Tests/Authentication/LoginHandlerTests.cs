using IdentityService.Application.Authorization;
using IdentityService.Application.Handler.Admin;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Models;
using Microsoft.AspNetCore.Http;
using OmidBank.Common.Cache;
using OmidBank.Common.Cookie;
using OmidBank.Common.JwtHelper;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Tests.Authentication;

public class LoginHandlerTests
{
    private readonly Mocks _m = new();
    private readonly FakeRedis _redis = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IJwtService> _jwt = new();
    private readonly Mock<IActiveTokenRepository> _activeTokens = new();
    private readonly Mock<IPanelSessionStore> _sessions = new();
    private readonly Mock<ILoginAttemptLimiter> _limiter = new();
    private readonly DefaultHttpContext _http = new();
    private readonly Guid _captchaToken = Guid.NewGuid();

    public LoginHandlerTests()
    {
        _redis.Write(string.Format(CacheKey.AdminCaptcha, _captchaToken), "AB12", ECacheTime.FiveMinutes);
        _userRepo.Setup(r => r.CheckPanelUserByUserNameAsync("admin", default)).ReturnsAsync(new PanelUserLoginModel
        {
            Id = 7, UserName = "admin", Password = "H:Aa@12345",
            RoleMenuModels = [new RoleMenuModel { RoleId = 1, RoleTitle = "Admin", MenuUrl = "/users" }],
        });
        _m.Users.Setup(u => u.GetAccessStateAsync(7, default)).ReturnsAsync(new PanelUserAccessState(7, "admin", true, 4));
        _jwt.Setup(j => j.GenerateAsync(7, "admin", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns("jwt-token");
    }

    private LoginHandler Handler() => new(_userRepo.Object, _m.Users.Object, _jwt.Object, new HttpContextAccessor { HttpContext = _http },
        _redis, _activeTokens.Object, _sessions.Object, _limiter.Object, _m.Hasher.Object, _m.Audit.Object, _m.UnitOfWork.Object, _m.Clock);

    private LoginQuery Query(string password = "Aa@12345", string captcha = "ab12") => new() { Username = "admin", Password = password, CaptchaToken = _captchaToken, CaptchaValue = captcha };

    [Fact]
    public async Task Success_saves_session_with_permission_version_and_sets_httponly_cookie()
    {
        var result = await Handler().Handle(Query(), default);

        Assert.Equal(EResponseStatusCode.DoneSuccessfully, result.StatusCode);
        Assert.Null(result.Data.Token);                                   // توکن فقط در کوکی
        _sessions.Verify(s => s.Save("jwt-token", 7, 4), Times.Once);
        _limiter.Verify(l => l.Reset("admin"), Times.Once);
        _m.Users.Verify(u => u.TouchLastLoginAsync(7, It.IsAny<DateTime>(), default), Times.Once);
        var cookie = _http.Response.Headers.SetCookie.ToString();
        Assert.Contains($"{CookieKey.Token}=jwt-token", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        _m.Audit.Verify(a => a.RecordAsync(SecurityAuditActions.LoginSucceeded, "PanelUser", "7", null, null, default, 7), Times.Once);
    }

    [Fact]
    public async Task Captcha_is_single_use_even_when_wrong()
    {
        var result = await Handler().Handle(Query(captcha: "zzzz"), default);

        Assert.Equal(LoginHandler.InvalidCaptchaMessage, result.Message);
        Assert.Empty(_redis.Store.Keys.Where(k => k.Contains(_captchaToken.ToString())));
        _userRepo.Verify(r => r.CheckPanelUserByUserNameAsync(It.IsAny<string>(), default), Times.Never);
    }

    [Fact]
    public async Task Wrong_captcha_is_audited_but_does_not_count_toward_lockout()
    {
        await Handler().Handle(Query(captcha: "zzzz"), default);

        // A4.11: ورود ناموفق به‌خاطر کپچا هم در لاگ امنیتی ثبت می‌شود
        _m.Audit.Verify(a => a.RecordAsync(SecurityAuditActions.LoginFailed, "PanelUser", "admin", null,
            It.Is<object>(o => o.ToString()!.Contains("Reason = captcha")), default, null), Times.Once);
        _m.UnitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
        _limiter.Verify(l => l.RegisterFailure(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Locked_user_is_rejected_before_captcha_is_consumed()
    {
        _limiter.Setup(l => l.IsLocked("admin")).Returns(true);

        var result = await Handler().Handle(Query(), default);

        Assert.Equal(LoginHandler.LockedMessage, result.Message);
        Assert.NotEmpty(_redis.Store);
        _m.Audit.Verify(a => a.RecordAsync(SecurityAuditActions.LoginFailed, "PanelUser", "admin", null,
            It.Is<object>(o => o.ToString()!.Contains("Reason = locked")), default, null), Times.Once);
    }

    [Fact]
    public async Task Wrong_password_registers_failure_and_is_audited()
    {
        var result = await Handler().Handle(Query(password: "wrong"), default);

        Assert.Equal(EResponseStatusCode.InvalidPassword, result.StatusCode);
        _limiter.Verify(l => l.RegisterFailure("admin"), Times.Once);
        _m.Audit.Verify(a => a.RecordAsync(SecurityAuditActions.LoginFailed, "PanelUser", "7", null, It.IsAny<object>(), default, null), Times.Once);
        _sessions.Verify(s => s.Save(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Inactive_user_gets_same_error_as_wrong_password()
    {
        _m.Users.Setup(u => u.GetAccessStateAsync(7, default)).ReturnsAsync(new PanelUserAccessState(7, "admin", false, 4));

        var inactive = await Handler().Handle(Query(), default);

        Assert.Equal(EResponseStatusCode.InvalidPassword, inactive.StatusCode);
        _jwt.Verify(j => j.GenerateAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Unknown_user_gets_same_error()
    {
        var result = await Handler().Handle(new LoginQuery { Username = "nobody", Password = "x", CaptchaToken = _captchaToken, CaptchaValue = "AB12" }, default);
        Assert.Equal(EResponseStatusCode.InvalidPassword, result.StatusCode);
    }
}
