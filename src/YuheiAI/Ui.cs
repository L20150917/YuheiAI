using System.Text;

namespace YuheiAI;

internal static class Ui
{
    public static bool NoColor { get; set; } =
        Environment.GetEnvironmentVariable("NO_COLOR") is not null ||
        Console.IsOutputRedirected;

    private static string C(string code, string s) => NoColor ? s : $"\u001b[{code}m{s}\u001b[0m";

    public static string Dim(string s) => C("2", s);
    public static string Bold(string s) => C("1", s);
    public static string Cyan(string s) => C("36", s);
    public static string Green(string s) => C("32", s);
    public static string Yellow(string s) => C("33", s);
    public static string Red(string s) => C("31", s);
    public static string Magenta(string s) => C("35", s);

    public static void Banner(AppConfig cfg)
    {
        Console.WriteLine();
        Console.WriteLine(Cyan(@"  __   __      _          _    ___ "));
        Console.WriteLine(Cyan(@"  \ \ / /     | |        (_)  |_ _|"));
        Console.WriteLine(Cyan(@"   \ V / _   _| |__   ___ _    | | "));
        Console.WriteLine(Cyan(@"    | || | | | '_ \ / _ \ |   | | "));
        Console.WriteLine(Cyan(@"    | || |_| | | | |  __/ |  |___|"));
        Console.WriteLine(Cyan(@"    |_| \__,_|_| |_|\___|_|      "));
        Console.WriteLine();
        Console.WriteLine($"  {Bold("YuheiAI")} {Dim("v1.0.0 · C# / .NET · cross-platform")}");
        Console.WriteLine($"  {Dim("provider:")} {ProviderLabel(cfg)}");
        Console.WriteLine($"  {Dim("model:")} {cfg.EffectiveModel}   {Dim("host:")} {HostOf(cfg.EffectiveBaseUrl)}");
        Console.WriteLine($"  {Dim("type /help for commands, /exit to quit")}");
        Console.WriteLine();
    }

    /// <summary>"豆包 Doubao / 火山方舟 Ark (doubao)" — falls back to the raw id.</summary>
    private static string ProviderLabel(AppConfig cfg)
    {
        var id = cfg.IsKnownProvider ? cfg.Preset.Id : cfg.Provider;
        return cfg.IsKnownProvider ? $"{cfg.Preset.Name} ({id})" : $"{id} {Dim("(unknown preset)")}";
    }

    private static string HostOf(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host : url;

    /// <summary>Print a streamed reply token by token; returns the full text.</summary>
    public static async Task<string> StreamReplyAsync(IAsyncEnumerable<string> tokens)
    {
        var sb = new StringBuilder();
        Console.Write(Green("YuheiAI › "));
        await foreach (var t in tokens)
        {
            Console.Write(t);
            sb.Append(t);
        }
        Console.WriteLine();
        Console.WriteLine();
        return sb.ToString();
    }

    public static void Error(string msg)
    {
        Console.WriteLine(Red($"  ✗ {msg}"));
        Console.WriteLine();
    }

    public static void Info(string msg)
    {
        Console.WriteLine(Dim($"  · {msg}"));
        Console.WriteLine();
    }
}
