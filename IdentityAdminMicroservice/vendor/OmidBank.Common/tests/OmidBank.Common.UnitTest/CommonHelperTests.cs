using FluentAssertions;
using Microsoft.AspNetCore.Http;
using OmidBank.Common.Helper;
using OmidBank.Common.Requests;

namespace OmidBank.Common.UnitTest;

public sealed class CommonHelperTests
{
    [Fact]
    public void GetRequestHeaders_maps_headers_and_auth()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["DeviceId"] = "0912";
        context.Request.Headers["DeviceVersion"] = "2.3";
        context.Request.Headers["X-Forwarded-For"] = "1.2.3.4";
        context.Request.Headers["User-Agent"] = "agent";
        context.Request.Headers["DeviceInfo"] = "info";
        context.Request.Headers["AppId"] = "1";
        context.Request.Headers["DeviceTypeId"] = "2";
        context.Request.Headers["TokenId"] = "tid";
        context.Request.Headers["ApiKeyInternal"] = "key";
        context.Request.Headers["AccessToken"] = "acc";
        context.Request.Headers["AppLanguage"] = "en";
        context.Request.Headers["Authorization"] = "Bearer tok";

        var info = CommonHelper.GetRequestHeaders(context);
        info.MobileNumber.Should().Be("0912");
        info.Version.Should().Be("2.3");
        info.Language.Should().Be(LanguageTypeEnum.En);
        info.Token.Should().Be("tok");
        info.AppId.Should().Be(AppEnum.MobileApp);
    }

    [Fact]
    public void GetRequestHeaders_handles_owp_and_basic_auth()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["AppId"] = "4";
        context.Request.Headers["AuthOwp"] = "owp-token";
        var info = CommonHelper.GetRequestHeaders(context);
        info.AppId.Should().Be(AppEnum.Owp);
        context.Request.Headers["Authorization"].ToString().Should().Be("owp-token");
        info.Token.Should().BeEmpty();
    }

    [Fact]
    public void GetRequestHeaders_defaults_missing_values()
    {
        var context = new DefaultHttpContext();
        var info = CommonHelper.GetRequestHeaders(context);
        info.Language.Should().Be(LanguageTypeEnum.Fa);
        info.AppId.Should().Be(AppEnum.Swagger);
        info.DeviceTypeId.Should().Be(DeviceTypeEnum.Swagger);
    }
}
