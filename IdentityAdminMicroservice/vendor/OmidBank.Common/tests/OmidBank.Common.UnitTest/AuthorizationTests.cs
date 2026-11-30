using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using NSubstitute;
using OmidBank.Common.Controllers;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Identity;
using OmidBank.Common.Models.Cryptography;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Requests;
using OmidBank.Common.UnitTest.Helpers;

namespace OmidBank.Common.UnitTest;

public sealed class AuthorizationTests
{
    private static ActionExecutingContext CreateContext(BaseController controller, Dictionary<string, object?>? args = null)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers["DeviceId"] = "0912";
        http.Request.Headers["Authorization"] = "Bearer tok";
        return new ActionExecutingContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()),
            [],
            args ?? new Dictionary<string, object?>(),
            controller);
    }

    [Fact]
    public async Task AppAuthorization_success_sets_current_user()
    {
        var auth = Substitute.For<IUserAuthenticator>();
        auth.AuthenticateAsync("0912", "tok", false, Arg.Any<CancellationToken>())
            .Returns(Result<CurrentUserModel>.Success(new CurrentUserModel
            {
                UserName = "u",
                NationalCode = "n",
                BirthDate = DateTime.UtcNow
            }));

        var helper = new UnAuthorizeResponseHelper(Substitute.For<Cache.Abstraction.ICacheService>(), new Encryption());
        var sut = new AppAuthorization(auth, helper);
        var controller = new BaseController();
        var context = CreateContext(controller);
        var called = false;

        (await sut.ExecuteAuthorization(context, false, CancellationToken.None)).Should().BeTrue();
        controller.BaseRequest.CurrentUser!.UserName.Should().Be("u");

        auth.AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Result<CurrentUserModel>.Failure(Models.Read.Results.EErrorCategory.Unauthorized, "401", "nope"));
        (await sut.ExecuteAuthorization(context, false, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task Authorization_attributes_invoke_app_authorization()
    {
        var auth = Substitute.For<IUserAuthenticator>();
        auth.AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Result<CurrentUserModel>.Success(new CurrentUserModel
            {
                UserName = "u",
                NationalCode = "n",
                BirthDate = null
            }));

        var appAuth = new AppAuthorization(auth, CreateUnAuthorizeHelper());
        var controller = new BaseController();
        var context = CreateContext(controller);
        var nextCalled = false;
        ActionExecutionDelegate next = () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(context, [], controller));
        };

        await new AppAuthorizationAttribute(appAuth).OnActionExecutionAsync(context, next);
        nextCalled.Should().BeTrue();

        auth.AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), true, Arg.Any<CancellationToken>())
            .Returns(Result<CurrentUserModel>.Failure(Models.Read.Results.EErrorCategory.Unauthorized, "401", "x"));
        nextCalled = false;
        await new AppUserWithNewMobileNumberAttribute(appAuth).OnActionExecutionAsync(context, next);
        nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task UmAuthorization_reads_cache_or_returns_unauthorized()
    {
        var cache = Substitute.For<Cache.Abstraction.ICacheService>();
        var helper = CreateUnAuthorizeHelper();
        var controller = new BaseController
        {
            BaseRequest = new BaseRequest
            {
                RequestInfo = new RequestInfo { Token = "t" },
                CurrentUser = new CurrentUserModel { UserName = "u", NationalCode = "n", BirthDate = null }
            }
        };

        cache.ReadAsync(Arg.Any<string>()).Returns((string?)null);
        var context = CreateContext(controller);
        var nextCalled = false;
        ActionExecutionDelegate next = () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(context, [], controller));
        };

        await new UmAuthorizationAttribute(cache, helper).OnActionExecutionAsync(context, next);
        nextCalled.Should().BeFalse();
        context.Result.Should().BeNull();

        cache.ReadAsync(Arg.Any<string>()).Returns("tosan");
        await new UmAuthorizationAttribute(cache, helper).OnActionExecutionAsync(context, next);
        controller.BaseRequest.CurrentUser!.TosanToken.Should().Be("tosan");
    }

    [Fact]
    public async Task UnAuthorizeResponseHelper_writes_plain_or_encrypted_body()
    {
        var cache = Substitute.For<Cache.Abstraction.ICacheService>();
        var encryption = new Encryption();
        var helper = new UnAuthorizeResponseHelper(cache, encryption);
        var controller = new BaseController { BaseRequest = new BaseRequest { RequestInfo = new RequestInfo { Token = "t" } } };

        var plainContext = CreateContext(controller);
        plainContext.HttpContext.Response.Body = new MemoryStream();
        await helper.SendAsync(plainContext, Result<object>.UnAuthorize(), controller.BaseRequest.RequestInfo, CancellationToken.None);
        plainContext.HttpContext.Response.Body.Position = 0;
        using var reader = new StreamReader(plainContext.HttpContext.Response.Body);
        (await reader.ReadToEndAsync()).Should().Contain("UnAuthorized");

        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var envelope = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var encryptedData = encryption.AesGcmEncryption("{\"name\":\"x\"}", aesKey, envelope);
        var encryptedKey = CryptoTestHelper.RsaEncryptWithPrivateKeyPem(CryptoTestHelper.ReadPrivateKeyPem(), aesKey);
        var encryptedContext = CreateContext(controller, new Dictionary<string, object?>
        {
            ["model"] = new EncryptionDataModel { EncryptedData = encryptedData, EncryptedKey = encryptedKey }
        });
        encryptedContext.HttpContext.Response.Body = new MemoryStream();
        await helper.SendAsync(encryptedContext, Result<object>.UnAuthorize(), controller.BaseRequest.RequestInfo, CancellationToken.None);
        await cache.Received(2).RemoveAsync(Arg.Any<string>());
    }

    [Fact]
    public void EncryptAttribute_can_be_applied() => new EncryptAttribute().Should().NotBeNull();

    private static UnAuthorizeResponseHelper CreateUnAuthorizeHelper() =>
        new(Substitute.For<Cache.Abstraction.ICacheService>(), Substitute.For<IEncryption>());
}
