namespace VistaUiaCli;

internal sealed class CliOptions
{
    public string Command { get; private set; } = string.Empty;
    public List<string> Positionals { get; } = new();
    public Dictionary<string, string> Options { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> AppArgs { get; } = new();

    public static CliOptions Parse(string[] args)
    {
        var options = new CliOptions();
        if (args.Length == 0)
        {
            return options;
        }

        options.Command = args[0];
        for (int i = 1; i < args.Length; i++)
        {
            string arg = args[i];
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                string key = arg[2..];
                string value = "true";
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    value = args[++i];
                }

                if (key.Equals("arg", StringComparison.OrdinalIgnoreCase))
                {
                    options.AppArgs.Add(value);
                }
                else
                {
                    options.Options[key] = value;
                }
            }
            else
            {
                options.Positionals.Add(arg);
            }
        }

        return options;
    }

    public string? Get(string key) => Options.TryGetValue(key, out string? value) ? value : null;

    public bool Has(string key) => Options.ContainsKey(key);

    public int GetInt(string key, int fallback)
    {
        string? value = Get(key);
        if (value is null)
        {
            return fallback;
        }

        if (!int.TryParse(value, out int parsed))
        {
            throw new CliException(4, "USAGE", $"Invalid --{key} '{value}'.");
        }

        return parsed;
    }

    public string Require(string key) => Get(key) ?? throw new CliException(4, "USAGE", $"Missing --{key}.");
}

internal sealed class CliException : Exception
{
    public string Code { get; }

    public int ExitCode { get; }

    public CliException(int exitCode, string code, string message)
        : base(message)
    {
        ExitCode = exitCode;
        Code = code;
    }
}
