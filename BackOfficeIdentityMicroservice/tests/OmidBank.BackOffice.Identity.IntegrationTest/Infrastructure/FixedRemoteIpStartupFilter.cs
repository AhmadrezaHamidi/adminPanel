using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>The in-process test server gives no client IP; this sets one, as Kestrel (or the forwarded headers) would.</summary>
public sealed class FixedRemoteIpStartupFilter(IPAddress ip) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = ip;
            return nextMiddleware();
        });
        next(app);
    };
}
