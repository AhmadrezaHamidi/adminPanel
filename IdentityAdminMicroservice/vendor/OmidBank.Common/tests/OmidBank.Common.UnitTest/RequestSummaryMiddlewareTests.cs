using System.Data.SqlClient;
using System.Net;
using System.Net.Sockets;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.Common.UnitTest.Helpers;

namespace OmidBank.Common.UnitTest;

public sealed class RequestSummaryMiddlewareTests
{
    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    [Fact]
    public async Task Invoke_skips_websocket_and_grpc()
    {
        var called = false;
        var sut = new RequestSummaryMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        }, NullLogger<RequestSummaryMiddleware>.Instance, new TestHostEnvironment());

        var ws = new DefaultHttpContext();
        ws.Request.Method = HttpMethods.Get;
        ws.Request.Headers.Connection = "Upgrade";
        ws.Request.Headers.Upgrade = "websocket";
        await sut.Invoke(ws);
        called.Should().BeTrue();

        called = false;
        var grpc = new DefaultHttpContext();
        grpc.Request.ContentType = "application/grpc";
        await sut.Invoke(grpc);
        called.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_maps_common_exceptions_to_problem_json()
    {
        await AssertStatus(new ValidationException([new ValidationFailure("f", "m")]), HttpStatusCode.BadRequest);
        await AssertStatus(new NonRecoverableException("x"), HttpStatusCode.UnprocessableContent);
        await AssertStatus(new RecoverableException("x"), HttpStatusCode.ServiceUnavailable);
        await AssertStatus(new DomainRuleViolationException("x"), HttpStatusCode.Conflict);
        await AssertStatus(new TimeoutException(), HttpStatusCode.RequestTimeout);
        await AssertStatus(new SocketException(), HttpStatusCode.InternalServerError);
        await AssertStatus(new UnauthorizedAccessException(), HttpStatusCode.Unauthorized);
        await AssertStatus(new ArgumentNullException("x"), HttpStatusCode.BadRequest);
        await AssertStatus(new ArgumentException("x"), HttpStatusCode.BadRequest);
        await AssertStatus(new InvalidOperationException("x"), HttpStatusCode.BadRequest);
        await AssertStatus(new KeyNotFoundException(), HttpStatusCode.NotFound);
        await AssertStatus(new Exception("x"), HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task Invoke_maps_sql_exceptions()
    {
        foreach (var number in new[] { 2601, 547, 2627, 999 })
        {
            var sut = new RequestSummaryMiddleware(_ => throw SqlExceptionFactory.Create(number),
                NullLogger<RequestSummaryMiddleware>.Instance, new TestHostEnvironment());
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            await sut.Invoke(context);
            context.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
        }
    }

    [Fact]
    public async Task Invoke_logs_successful_http_request()
    {
        var sut = new RequestSummaryMiddleware(ctx =>
        {
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/json";
            return ctx.Response.WriteAsync("{\"ok\":true}");
        }, NullLogger<RequestSummaryMiddleware>.Instance, new TestHostEnvironment());

        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/test";
        context.Request.ContentType = "application/json";
        context.Request.Body = new MemoryStream("{\"a\":1}"u8.ToArray());
        context.Response.Body = new MemoryStream();
        await sut.Invoke(context);
        context.Response.StatusCode.Should().Be(200);
    }

    private static async Task AssertStatus(Exception exception, HttpStatusCode expected)
    {
        var sut = new RequestSummaryMiddleware(_ => throw exception, NullLogger<RequestSummaryMiddleware>.Instance, new TestHostEnvironment());
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        await sut.Invoke(context);
        context.Response.StatusCode.Should().Be((int)expected);
    }
}
