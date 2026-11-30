using FluentAssertions;
using OmidBank.Common.Cache.Constants;
using OmidBank.Common.Cache.Enums;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Domain;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Identity;
using OmidBank.Common.Models.Cryptography;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Observability.CommonLogging;
using OmidBank.Common.Observability.Contracts;
using OmidBank.Common.Requests;

namespace OmidBank.Common.UnitTest;

public sealed class DtoAndResultSmokeTests
{
    [Fact]
    public void Dtos_enums_and_constants_expose_members()
    {
        _ = CacheKey.TosanUserSessionId;
        _ = CacheKey.AdminCaptcha;
        _ = ECacheTime.OneDay;
        _ = AppEnum.Owp;
        _ = DeviceTypeEnum.Android;
        _ = LanguageTypeEnum.En;
        _ = EErrorCategory.Business;
        _ = ECommonLogEventIds.Process;
        _ = ELogTiers.Silver;

        _ = new EncryptionDataModel { EncryptedData = "d", EncryptedKey = "k" };
        _ = new BaseRequest { CurrentUser = new CurrentUserModel
        {
            UserName = "u",
            NationalCode = "n",
            BirthDate = DateTime.UtcNow
        }};
        _ = new RequestInfo { Token = "t", APIKey = "a", NationalCode = "n" };

        var validation = new ValidationError("f", "m");
        var error = new ApiError(EErrorCategory.Validation, "c", "m", [validation]);
        error.ValidationErrors.Should().ContainSingle();

        var success = Result<string>.Success("ok");
        success.IsSuccess.Should().BeTrue();
        var failure = Result<string>.Failure(EErrorCategory.Internal, "x", "y");
        failure.IsSuccess.Should().BeFalse();
        var unauth = Result<string>.UnAuthorize();
        unauth.StatusCode.Should().Be(220);

        _ = new HttpResilienceOptions { CircuitBreaker = new CircuitBreakerOptions() };

        typeof(IUserAuthenticator).IsInterface.Should().BeTrue();
        typeof(IUnitOfWork).IsInterface.Should().BeTrue();
        typeof(IHasBusinessId).IsInterface.Should().BeTrue();
    }
}
