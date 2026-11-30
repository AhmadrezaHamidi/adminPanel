using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OmidBank.Common.Cache.Service;
using OmidBank.Common.Controllers;
using OmidBank.Common.Idempotency;
using OmidBank.Common.Requests;

namespace OmidBank.Common.UnitTest;

public sealed class IdempotencyFilterTests
{
    private readonly IdempotencyFilter _sut = new(new IdempotencyGuard(new CacheService(
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
        NullLogger<CacheService>.Instance,
        [])));

    private sealed class TestController : BaseController;

    private static TestController ControllerFor(string? nationalCode)
    {
        var controller = new TestController();
        if (nationalCode is not null)
            controller.BaseRequest = new BaseRequest
            {
                CurrentUser = new CurrentUserModel { UserName = "user", NationalCode = nationalCode, BirthDate = null }
            };
        return controller;
    }

    private static ActionExecutingContext Executing(
        string? key,
        object? payload = null,
        string? nationalCode = "0012345678",
        string path = "/api/v1/things")
    {
        var http = new DefaultHttpContext();
        http.Request.Method = "POST";
        http.Request.Path = path;
        if (key is not null)
            http.Request.Headers[IdempotencyOptions.HeaderName] = key;

        var arguments = new Dictionary<string, object?>
        {
            ["request"] = payload ?? new { Amount = 10 },
            ["ct"] = CancellationToken.None
        };
        return new ActionExecutingContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(),
            arguments,
            ControllerFor(nationalCode));
    }

    private static ActionExecutionDelegate Next(
        ActionExecutingContext context,
        IActionResult? result,
        Exception? exception = null,
        bool handled = false,
        Action? onCall = null) =>
        () =>
        {
            onCall?.Invoke();
            return Task.FromResult(new ActionExecutedContext(context, context.Filters, context.Controller)
            {
                Result = result,
                Exception = exception,
                ExceptionHandled = handled
            });
        };

    [Fact]
    public async Task Request_without_a_key_runs_normally_and_is_not_touched()
    {
        var context = Executing(key: null);
        var calls = 0;

        await _sut.OnActionExecutionAsync(context, Next(context, new OkObjectResult("x"), onCall: () => calls++));

        calls.Should().Be(1);
        context.Result.Should().BeNull();
    }

    [Fact]
    public async Task Blank_key_is_treated_as_no_key()
    {
        var context = Executing(key: "   ");
        var calls = 0;

        await _sut.OnActionExecutionAsync(context, Next(context, new OkObjectResult("x"), onCall: () => calls++));

        calls.Should().Be(1);
    }

    [Fact]
    public async Task Overlong_key_is_rejected_without_running_the_action()
    {
        var context = Executing(new string('k', IdempotencyOptions.MaxKeyLength + 1));
        var calls = 0;

        await _sut.OnActionExecutionAsync(context, Next(context, new OkObjectResult("x"), onCall: () => calls++));

        calls.Should().Be(0);
        ((ContentResult)context.Result!).StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Repeat_with_the_same_key_replays_the_stored_response_without_running_the_action()
    {
        var calls = 0;
        var first = Executing("abc");
        await _sut.OnActionExecutionAsync(first, Next(first, new OkObjectResult(new { Done = true }), onCall: () => calls++));

        var repeat = Executing("abc");
        await _sut.OnActionExecutionAsync(repeat, Next(repeat, new OkObjectResult(new { Done = false }), onCall: () => calls++));

        calls.Should().Be(1);
        var replay = (ContentResult)repeat.Result!;
        replay.StatusCode.Should().Be(StatusCodes.Status200OK);
        replay.Content.Should().Be("{\"done\":true}");
        repeat.HttpContext.Response.Headers[IdempotencyFilter.ReplayedHeader].ToString().Should().Be("true");
    }

    [Fact]
    public async Task Accepted_responses_keep_their_status_when_replayed()
    {
        var first = Executing("acc");
        await _sut.OnActionExecutionAsync(first, Next(first, new AcceptedResult(location: null, value: new { Pending = 1 })));

        var repeat = Executing("acc");
        await _sut.OnActionExecutionAsync(repeat, Next(repeat, null));

        ((ContentResult)repeat.Result!).StatusCode.Should().Be(StatusCodes.Status202Accepted);
    }

    [Fact]
    public async Task Object_result_without_a_status_is_stored_as_ok()
    {
        var first = Executing("nostatus");
        await _sut.OnActionExecutionAsync(first, Next(first, new ObjectResult("v")));

        var repeat = Executing("nostatus");
        await _sut.OnActionExecutionAsync(repeat, Next(repeat, null));

        ((ContentResult)repeat.Result!).StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Bodiless_success_is_replayed_as_a_status_code()
    {
        var first = Executing("nocontent");
        await _sut.OnActionExecutionAsync(first, Next(first, new NoContentResult()));

        var repeat = Executing("nocontent");
        await _sut.OnActionExecutionAsync(repeat, Next(repeat, null));

        repeat.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task Same_key_with_a_different_payload_is_rejected()
    {
        var first = Executing("reuse", new { Amount = 10 });
        await _sut.OnActionExecutionAsync(first, Next(first, new OkObjectResult("x")));

        var other = Executing("reuse", new { Amount = 99 });
        var calls = 0;
        await _sut.OnActionExecutionAsync(other, Next(other, new OkObjectResult("y"), onCall: () => calls++));

        calls.Should().Be(0);
        ((ContentResult)other.Result!).StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);
    }

    [Fact]
    public async Task Repeat_while_the_first_request_is_running_is_a_conflict()
    {
        var first = Executing("running");
        ActionExecutingContext? second = null;

        await _sut.OnActionExecutionAsync(first, () =>
        {
            second = Executing("running");
            return _sut.OnActionExecutionAsync(second, Next(second, new OkObjectResult("y")))
                .ContinueWith(_ => new ActionExecutedContext(first, first.Filters, first.Controller)
                {
                    Result = new OkObjectResult("x")
                });
        });

        ((ContentResult)second!.Result!).StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Different_users_may_use_the_same_key()
    {
        var calls = 0;
        var alice = Executing("shared", nationalCode: "111");
        await _sut.OnActionExecutionAsync(alice, Next(alice, new OkObjectResult("a"), onCall: () => calls++));

        var bob = Executing("shared", nationalCode: "222");
        await _sut.OnActionExecutionAsync(bob, Next(bob, new OkObjectResult("b"), onCall: () => calls++));

        calls.Should().Be(2);
    }

    [Fact]
    public async Task Anonymous_callers_are_scoped_by_their_authorization_header()
    {
        var calls = 0;
        var first = Executing("anon", nationalCode: null);
        first.HttpContext.Request.Headers.Authorization = "Bearer one";
        await _sut.OnActionExecutionAsync(first, Next(first, new OkObjectResult("a"), onCall: () => calls++));

        var second = Executing("anon", nationalCode: null);
        second.HttpContext.Request.Headers.Authorization = "Bearer two";
        await _sut.OnActionExecutionAsync(second, Next(second, new OkObjectResult("b"), onCall: () => calls++));

        calls.Should().Be(2);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(500)]
    public async Task Failed_response_releases_the_key_so_the_caller_can_retry(int status)
    {
        var calls = 0;
        var first = Executing("retry");
        await _sut.OnActionExecutionAsync(first, Next(first, new ObjectResult("bad") { StatusCode = status }, onCall: () => calls++));

        var again = Executing("retry");
        await _sut.OnActionExecutionAsync(again, Next(again, new OkObjectResult("ok"), onCall: () => calls++));

        calls.Should().Be(2);
        again.Result.Should().BeNull();
    }

    [Fact]
    public async Task Unhandled_exception_releases_the_key()
    {
        var calls = 0;
        var first = Executing("boom");
        await _sut.OnActionExecutionAsync(first, Next(first, null, new InvalidOperationException(), onCall: () => calls++));

        var again = Executing("boom");
        await _sut.OnActionExecutionAsync(again, Next(again, new OkObjectResult("ok"), onCall: () => calls++));

        calls.Should().Be(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Results_that_cannot_be_stored_release_the_key(bool handledException)
    {
        var calls = 0;
        var first = Executing("empty");
        var exception = handledException ? new InvalidOperationException() : null;
        await _sut.OnActionExecutionAsync(first, Next(first, new EmptyResult(), exception, handledException, () => calls++));

        var again = Executing("empty");
        await _sut.OnActionExecutionAsync(again, Next(again, new OkObjectResult("ok"), onCall: () => calls++));

        calls.Should().Be(2);
    }

    [Fact]
    public async Task Status_result_outside_2xx_is_not_stored()
    {
        var calls = 0;
        var first = Executing("notfound");
        await _sut.OnActionExecutionAsync(first, Next(first, new NotFoundResult(), onCall: () => calls++));

        var again = Executing("notfound");
        await _sut.OnActionExecutionAsync(again, Next(again, new OkObjectResult("ok"), onCall: () => calls++));

        calls.Should().Be(2);
    }

    [Fact]
    public void Attribute_installs_the_filter_after_authentication_filters()
    {
        var attribute = new IdempotentAttribute();

        attribute.ImplementationType.Should().Be(typeof(IdempotencyFilter));
        attribute.Order.Should().BeGreaterThan(3);
    }
}
