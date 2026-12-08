using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Endpoints.Host;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>
/// The real host (Program) over a real SQL Server and Redis in containers. Migrations and the first admin come from
/// the host's own Development start-up; only Shahkar, an external service, is replaced.
/// </summary>
public sealed class BackOfficeIdentityApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUserName = "panel.owner";
    public const string AdminPassword = "Change1234";

    private readonly MsSqlContainer _sql = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder()
        .WithImage("redis:7.2")
        .Build();

    public FakeIdentityVerifier Shahkar { get; } = new();

    public string RedisConnectionString => _redis.GetConnectionString();

    /// <summary>The service's own database on the container (not master).</summary>
    public string SqlConnectionString =>
        new SqlConnectionStringBuilder(_sql.GetConnectionString()) { InitialCatalog = "OmidBank.AdminPanel" }.ConnectionString;

    /// <summary>The seeded admin, signed in once: every key of this service.</summary>
    public ApiClient Admin { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_sql.StartAsync(), _redis.StartAsync());
        Admin = await new Authenticator(this).SignInFirstTimeAsync(AdminUserName, AdminPassword);
    }

    /// <summary>A client like the panel's browser: HTTPS (the token cookie is Secure) and a fixed User-Agent (SESS-07).</summary>
    public ApiClient NewClient(string userAgent = ApiClient.DefaultUserAgent) =>
        new(CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }), userAgent);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", SqlConnectionString);
        builder.UseSetting("ConnectionStrings:Redis", RedisConnectionString);
        builder.UseSetting("Development:ApplyMigrations", "true");
        builder.UseSetting("Development:SeedData", "true");
        builder.UseSetting("Development:AdminUserName", AdminUserName);
        builder.UseSetting("Development:AdminPassword", AdminPassword);
        builder.UseSetting("Otp:TestMode", "true");
        builder.UseSetting("PanelUsers:ShahkarEnabled", "true");
        builder.UseSetting("Maintenance:Enabled", "false");
        builder.UseSetting("Login:MaxSessions", "1");

        builder.ConfigureTestServices(services => services.AddSingleton<IIdentityVerifier>(Shahkar));
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(_sql.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }
}
