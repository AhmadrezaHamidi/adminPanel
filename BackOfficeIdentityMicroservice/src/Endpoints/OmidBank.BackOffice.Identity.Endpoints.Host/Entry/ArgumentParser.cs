namespace OmidBank.BackOffice.Identity.Endpoints.Host.Entry;

public static class ArgumentParser
{
    public const string ApiFlag = "--api";
    public const string MigrateFlag = "--migrate";

    public const string Usage = "Usage: [--api] | [--migrate]";

    public static bool TryParse(string[] args, out AppMode mode, out string? error)
    {
        mode = AppMode.Api;
        error = null;

        var api = false;
        var migrate = false;

        foreach (var arg in args)
        {
            if (string.Equals(arg, ApiFlag, StringComparison.OrdinalIgnoreCase))
            {
                api = true;
                continue;
            }

            if (string.Equals(arg, MigrateFlag, StringComparison.OrdinalIgnoreCase))
            {
                migrate = true;
                continue;
            }
        }

        if (api && migrate)
        {
            error = $"Arguments '{ApiFlag}' and '{MigrateFlag}' are mutually exclusive. {Usage}";
            return false;
        }

        mode = migrate ? AppMode.Migrate : AppMode.Api;
        return true;
    }
}
