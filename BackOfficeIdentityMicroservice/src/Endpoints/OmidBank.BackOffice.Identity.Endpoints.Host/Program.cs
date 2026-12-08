using OmidBank.BackOffice.Identity.Endpoints.Host.Entry;

if (!ArgumentParser.TryParse(args, out var mode, out var error))
{
    Console.Error.WriteLine(error);
    return 1;
}

if (mode == AppMode.Migrate)
    return await MigrationRunner.RunAsync(args);

var builder = WebApplication.CreateBuilder(args);
ApiHostRunner.ConfigureServices(builder);

var app = builder.Build();
ApiHostRunner.ConfigurePipeline(app);
await ApiHostRunner.PrepareAsync(app);

await app.RunAsync();
return 0;

namespace OmidBank.BackOffice.Identity.Endpoints.Host
{
    public partial class Program
    {
    }
}
