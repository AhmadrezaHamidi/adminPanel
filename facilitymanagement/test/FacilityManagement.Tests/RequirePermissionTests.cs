using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Authorization;

namespace FacilityManagement.Tests;

/// <summary>
/// [RequirePermission] از OmidBank.Common.Authorization (مشترک Identity و Facility): متن و کد پاسخ ۴۰۱ / ۴۰۳ / ۵۰۳ و منطق کلیدها.
/// متن‌ها عمداً کامل نوشته شده‌اند تا هر تغییر ناخواسته‌ای در متن پیام کاربر (که فرانت هم نشان می‌دهد) شکست بخورد.
/// </summary>
public class RequirePermissionTests
{
    private const string Unauthorized = "نشست نامعتبر است؛ دوباره وارد شوید.";
    private const string Forbidden = "به این بخش دسترسی ندارید.";
    private const string Unavailable = "سرویس احراز هویت در دسترس نیست؛ چند لحظه بعد دوباره تلاش کنید.";

    private sealed class Provider : IPanelAccessProvider
    {
        public PanelAccess? Access;
        public bool Down;

        public string? ReadToken(HttpContext httpContext)
        {
            var h = httpContext.Request.Headers.Authorization.ToString();
            return h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? h.Substring(7) : null;
        }

        public Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken) =>
            Down ? throw new HttpRequestException("identity down") : Task.FromResult(Access);
    }

    private static PanelAccess User(params string[] keys) =>
        new PanelAccess(1, "u", "کاربر", "T1", "150002", "بازار", PanelScopeType.Branch, "150002", new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase));

    private static async Task<(IActionResult? Result, HttpContext Http)> Run(string[] required, Provider provider, string? bearer = "token")
    {
        var services = new ServiceCollection().AddLogging().AddSingleton<IPanelAccessProvider>(provider).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        if (bearer != null) http.Request.Headers.Authorization = "Bearer " + bearer;
        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
        await new RequirePermissionAttribute(required).OnAuthorizationAsync(context);
        return (context.Result, http);
    }

    private static (int Status, string? Message) Body(IActionResult? result)
    {
        var o = Assert.IsType<ObjectResult>(result);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(o.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var message = doc.RootElement.GetProperty("message").GetString();
        Assert.False(doc.RootElement.GetProperty("isSuccess").GetBoolean());
        return (o.StatusCode!.Value, message);
    }

    [Fact]
    public void Message_texts_are_the_ones_the_user_sees()
    {
        Assert.Equal(Unauthorized, RequirePermissionAttribute.UnauthorizedMessage);
        Assert.Equal(Forbidden, RequirePermissionAttribute.ForbiddenMessage);
        Assert.Equal(Unavailable, RequirePermissionAttribute.UnavailableMessage);
    }

    [Fact]
    public async Task No_token_and_unknown_token_give_401_with_the_session_text()
    {
        Assert.Equal((401, Unauthorized), Body((await Run(new[] { "facility.companies.view" }, new Provider { Access = User("facility.companies.view") }, bearer: null)).Result));
        Assert.Equal((401, Unauthorized), Body((await Run(new[] { "facility.companies.view" }, new Provider { Access = null })).Result));
    }

    [Fact]
    public async Task Missing_key_gives_403_with_the_access_text()
    {
        var (result, _) = await Run(new[] { "facility.audit.restore" }, new Provider { Access = User("facility.companies.view") });
        Assert.Equal((403, Forbidden), Body(result));
    }

    [Fact]
    public async Task One_of_several_keys_is_enough_and_the_access_is_kept_for_the_request()
    {
        var (result, http) = await Run(new[] { "facility.audit.restore", "facility.companies.view" }, new Provider { Access = User("facility.companies.view") });
        Assert.Null(result);
        Assert.Equal("u", http.GetPanelAccess()!.UserName);
    }

    [Fact]
    public async Task No_key_means_only_a_valid_session_is_needed()
    {
        Assert.Null((await Run(Array.Empty<string>(), new Provider { Access = User() })).Result);
        Assert.Equal(401, Body((await Run(Array.Empty<string>(), new Provider { Access = null })).Result).Status);
    }

    [Fact]
    public async Task Identity_down_gives_503_with_the_unavailable_text_and_is_not_a_401()
    {
        var (result, _) = await Run(new[] { "facility.companies.view" }, new Provider { Down = true });
        Assert.Equal((503, Unavailable), Body(result));
    }
}
