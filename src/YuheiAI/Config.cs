using System.Text.Json;
using System.Text.Json.Serialization;

namespace YuheiAI;

/// <summary>
/// Runtime configuration. Resolution order:
///   1. Environment variables (highest priority)
///   2. User config file: ~/.yuhei/config.json
///   3. Built-in defaults
/// </summary>
public sealed class AppConfig
{
    [JsonPropertyName("baseUrl")]
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";

    [JsonPropertyName("apiKey")]
    public string ApiKey { get; set; } = "";

    [JsonPropertyName("model")]
    public string Model { get; set; } = "gpt-4o-mini";

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; } = 0.7;

    [JsonPropertyName("maxTokens")]
    public int MaxTokens { get; set; } = 2048;

    [JsonPropertyName("systemPrompt")]
    public string SystemPrompt { get; set; } = "You are YuheiAI, a concise and helpful assistant.";

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = true;

    private static readonly JsonSerializerOptions Io = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string HomeDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".yuhei");

    public static string ConfigPath => Path.Combine(HomeDir, "config.json");

    public static string HistoryDir => Path.Combine(HomeDir, "history");

    public static AppConfig Load()
    {
        var cfg = new AppConfig();

        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var loaded = JsonSerializer.Deserialize<AppConfig>(json);
                if (loaded is not null) cfg = loaded;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[yuhei] config read failed: {ex.Message}");
        }

        // Environment variables override the file.
        cfg.BaseUrl = Env("YUHEI_BASE_URL") ?? cfg.BaseUrl;
        cfg.ApiKey = Env("YUHEI_API_KEY") ?? Env("OPENAI_API_KEY") ?? cfg.ApiKey;
        cfg.Model = Env("YUHEI_MODEL") ?? cfg.Model;
        if (double.TryParse(Env("YUHEI_TEMPERATURE"), out var t)) cfg.Temperature = t;

        return cfg;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(HomeDir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(this, Io));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[yuhei] config write failed: {ex.Message}");
        }
    }

    /// <summary>Write a template config on first run so users know what to edit.</summary>
    public static void EnsureTemplate()
    {
        if (File.Exists(ConfigPath)) return;
        try
        {
            Directory.CreateDirectory(HomeDir);
            new AppConfig().Save();
        }
        catch { /* non-fatal */ }
    }

    public string DisplayEndpoint => $"{BaseUrl.TrimEnd('/')}/chat/completions";

    private static string? Env(string name)
    {
        var v = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(v) ? null : v;
    }
}
