using System.Text.Json;
using IdentityService.Application.Services.SecurityEvents;
using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using IdentityService.Domain.IRepositories;
using IdentityService.Domain.Models.User;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Cache;
using OmidBank.Common.Cookie;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Interface;
using OmidBank.Common.JwtHelper;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin;

public sealed class LogoutHandler : IBaseHandler<LogoutQuery, BaseMessageResponse<LogoutResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IActiveTokenRepository _activeTokenRepository;
    private readonly IAdminHandlerUtility _handlerUtility;
    private readonly IRedisCacheManager _redisCacheManager;
    private readonly IJwtService _jwtService;
    private readonly string _jwtTokenEncryptorKey;
    private readonly ISecurityEventLogger _securityEvents;

    public LogoutHandler(IConfiguration configuration, IUserRepository userRepository, IJwtService jwtService, IAdminHandlerUtility handlerUtility, IRedisCacheManager redisCacheManager, IActiveTokenRepository activeTokenRepository,
        ISecurityEventLogger securityEvents)
    {
        _securityEvents = securityEvents;
        _activeTokenRepository = activeTokenRepository;
        _userRepository = userRepository;
        _jwtService = jwtService;
        _jwtTokenEncryptorKey = configuration["JwtTokenEncryptorKey"];
        _handlerUtility = handlerUtility;
        _redisCacheManager = redisCacheManager;
    }

    public async Task<BaseMessageResponse<LogoutResponse>> Handle(LogoutQuery query, CancellationToken cancellationToken)
    {
        var response = MessageResponse.GenerateMessageResponse<LogoutResponse>(EResponseStatusCode.DoneSuccessfully, new());
        
        // فرانت توکن را با هدر Bearer می‌فرستد و کوکی ندارد؛ پس اول توکن درخواست، بعد کوکی
        var token = !string.IsNullOrWhiteSpace(query.Token) ? query.Token : _handlerUtility.ReadCookie(CookieKey.Token);
        if (string.IsNullOrWhiteSpace(token))
            return response;

        // پنتست CONF-12 / LOG-01: فقط خروج از نشست واقعی ثبت شود (نه هر درخواست Logout با توکن ساختگی)
        var sessionKey = string.Format(CacheKey.TosanUserSessionId, token);
        var wasActive = _redisCacheManager.Read(sessionKey) != null;

        await _activeTokenRepository.DeActiveTokenAsync(token, cancellationToken);
        _redisCacheManager.Remove(sessionKey);

        if (wasActive)
        {
            var valid = _jwtService.ValidateToken(token);
            await _securityEvents.LogAsync(PanelSecurityEventType.Logout, true,
                valid.Item1 ? (int)valid.Item3.UserId : null,
                valid.Item1 ? valid.Item3.UserName : null);
        }

        return response;
    }
}

public sealed record LogoutQuery(string Token) : BaseQuery<BaseMessageResponse<LogoutResponse>>;

public sealed class LogoutResponse
{
}