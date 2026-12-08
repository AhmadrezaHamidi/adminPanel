using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Client;
using OmidBank.FacilityContracts.Api.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
// QA FCN-22: a query value that does not bind (e.g. Page=abc) is the client's 400, also in Development (was 500).
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.AddBackOfficeIdentityAuthentication(builder.Configuration);

builder.Services.AddOptions<ContractDownloadOptions>()
    .Bind(builder.Configuration.GetSection(ContractDownloadOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// منبع واقعی (adapter سامانهٔ قرارداد) هنوز نیست؛ بدون UseSampleSource سرویس بالا نمی‌آید.
// قراردادهای نمونه (mock) فقط در Development و تست‌ها؛ Staging/Production با آن بالا نمی‌آیند (docs/README.deploy.fa.md).
var sampleAllowed = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");
if (builder.Configuration.GetValue<bool>($"{ContractDownloadOptions.SectionName}:UseSampleSource"))
{
    if (!sampleAllowed)
        throw new InvalidOperationException(
            $"FacilityContracts:UseSampleSource (sample contracts) is for Development only, not '{builder.Environment.EnvironmentName}'.");
    builder.Services.AddSingleton<IFacilityContractSource, SampleFacilityContractSource>();
}
else
    throw new InvalidOperationException("Facility contract source is not configured (FacilityContracts:UseSampleSource=false and no adapter).");

builder.Services.AddScoped<FacilityContractService>();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(ContractEndpoints.DownloadRateLimit, context =>
    {
        var limit = context.RequestServices.GetRequiredService<IOptions<ContractDownloadOptions>>().Value.DownloadsPerMinute;
        var user = context.User.FindFirstValue(PanelClaimTypes.UserId) ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(user, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health/live").AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapContractEndpoints();

app.Run();

/// <summary>برای WebApplicationFactory در تست‌ها.</summary>
public partial class Program;
