using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>کار ادمین بدون تأیید انجام می‌شود ولی با انجام‌دهنده، مسیر، نتیجه و ورودی بدون رمز لاگ می‌خورد.</summary>
public class AdminActionAuditTests
{
    private sealed record ResetRequest(Guid Id, string NewPassword, string BranchCode);

    [Fact]
    public void input_is_logged_without_passwords_tokens_or_codes()
    {
        var text = AdminActionAuditFilter.Describe(new Dictionary<string, object?>
        {
            ["request"] = new ResetRequest(Guid.Empty, "Secret123!", "1001"),
            ["ct"] = CancellationToken.None
        });

        text.Should().Contain("\"NewPassword\":\"***\"").And.Contain("\"BranchCode\":\"1001\"").And.NotContain("Secret123!");
    }

    [Theory]
    [InlineData("POST", true, 200, true, true)]
    [InlineData("PUT", true, 400, true, false)]
    [InlineData("GET", true, 200, false, false)]
    [InlineData("POST", false, 200, false, false)]
    public async Task every_admin_change_is_logged_with_its_result(string method, bool panelEndpoint, int status,
        bool logged, bool success)
    {
        var log = Substitute.For<ISecurityEventLog>();
        var filter = new AdminActionAuditFilter(log, NullLogger<AdminActionAuditFilter>.Instance);
        var userId = Guid.NewGuid();
        var (executing, next) = Context(method, panelEndpoint, status, userId);

        await filter.OnActionExecutionAsync(executing, next);

        if (!logged)
        {
            await log.DidNotReceiveWithAnyArgs().WriteNowAsync(default, default, default, default, default, default);
            return;
        }

        await log.Received(1).WriteNowAsync(ESecurityEventType.AdminAction, success, userId, Arg.Is<string?>(name => name == null),
            Arg.Is<string>(reason => reason.StartsWith($"{method} api/v1/panel-users/{{id:guid}}/roles → {status}")),
            Arg.Any<CancellationToken>());
    }

    private static (ActionExecutingContext, ActionExecutionDelegate) Context(string method, bool panelEndpoint, int status, Guid id)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = method;
        var route = new RouteData();
        route.Values["controller"] = "PanelUsers";
        route.Values["id"] = id.ToString();
        var descriptor = new ActionDescriptor
        {
            AttributeRouteInfo = new() { Template = "api/v1/panel-users/{id:guid}/roles" },
            FilterDescriptors = panelEndpoint
                ? [new FilterDescriptor(new PanelAuthorizeAttribute("admin.users.write"), FilterScope.Action)]
                : []
        };
        var action = new ActionContext(http, route, descriptor);
        var executing = new ActionExecutingContext(action, [], new Dictionary<string, object?> { ["id"] = id }, new object());
        ActionExecutionDelegate next = () => Task.FromResult(new ActionExecutedContext(action, [], new object())
        {
            Result = new ObjectResult(null) { StatusCode = status }
        });
        return (executing, next);
    }
}
