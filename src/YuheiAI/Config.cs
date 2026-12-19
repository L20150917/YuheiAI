using System.Text.Json;
using System.Text.Json.Serialization;

namespace YuheiAI;

/// <summary>
/// An OpenAI-compatible provider preset. Picking a preset fills in the endpoint
/// and a sensible default model, so the user only needs to supply a key.
/// </summary>
public sealed class ProviderPreset
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string BaseUrl { get; init; } = "";
    public string Model { get; init; } = "";

    /// <summary>Environment variable that conventionally holds this provider's key.</summary>
    public string? KeyEnv { get; init; }

    /// <summary>Accepts the Ark-style {"thinking":{"type":"disabled"}} switch.</summary>
    public bool ThinkingSwitch { get; init; }

    /// <summary>Short hint shown by /provider.</summary>
    public string Note { get; init; } = "";

    public string[] Aliases { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Runtime configuration. Resolution order:
///   1. Environment variables (highest priority)
///   2. User config file: ~/.yuhei/config.json
///   3. Provider preset defaults
/// </summary>
public sealed class AppConfig
{
    /// <summary>Provider preset id, e.g. "doubao", "openai", "deepseek".</summary>
    [JsonPropertyName("provider")]
    public string Provider { get; set; } = "openai";

    /// <summary>API root, without /chat/completions. Empty = follow the preset.</summary>
    [JsonPropertyName("baseUrl")]
    public string BaseUrl { get; set; } = "";

    [JsonPropertyName("apiKey")]
    public string ApiKey { get; set; } = "";

    /// <summary>Model name or endpoint id (e.g. doubao ep-…). Empty = follow the preset.</summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = "";

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; } = 0.7;

    [JsonPropertyName("maxTokens")]
    public int MaxTokens { get; set; } = 2048;

    [JsonPropertyName("systemPrompt")]
    public string SystemPrompt { get; set; } = "You are YuheiAI, a concise and helpful assistant.";

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = true;

    /// <summary>
    /// Deep-thinking switch for providers that support it (Doubao / Ark):
    /// null = do not send the field, false = disable, true = enable.
    /// </summary>
    [JsonPropertyName("thinking")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Thinking { get; set; }

    // ---------------------------------------------------------------- presets

    public static readonly IReadOnlyList<ProviderPreset> Presets = new ProviderPreset[]
    {
        new()
        {
            Id = "doubao",
            Name = "豆包 Doubao / 火山方舟 Ark",
            BaseUrl = "https://ark.cn-beijing.volces.com/api/v3",
            Model = "doubao-seed-2-2-turbo-261215",
            KeyEnv = "ARK_API_KEY",
            ThinkingSwitch = true,
            Note = "model 可填 doubao-* 模型名，也可填控制台的推理接入点 ep-…",
            Aliases = new[] { "ark", "volc", "volces", "volcengine", "豆包", "火山", "方舟" }
        },
        new()
        {
            Id = "openai",
            Name = "OpenAI",
            BaseUrl = "https://api.openai.com/v1",
            Model = "gpt-4o-mini",
            KeyEnv = null,
            Note = "官方接口；第三方中转改 baseUrl 即可",
            Aliases = new[] { "gpt", "chatgpt" }
        },
        new()
        {
            Id = "deepseek",
            Name = "DeepSeek / 深度求索",
            BaseUrl = "https://api.deepseek.com/v1",
            Model = "deepseek-chat",
            KeyEnv = "DEEPSEEK_API_KEY",
            Note = "deepseek-chat 走对话，deepseek-reasoner 走推理",
            Aliases = new[] { "ds", "深度求索" }
        },
        new()
        {
            Id = "moonshot",
            Name = "Moonshot / Kimi",
            BaseUrl = "https://api.moonshot.cn/v1",
            Model = "moonshot-v1-8k",
            KeyEnv = "MOONSHOT_API_KEY",
            Note = "国内 endpoint 为 api.moonshot.cn",
            Aliases = new[] { "kimi", "月之暗面" }
        },
        new()
        {
            Id = "qwen",
            Name = "通义千问 Qwen (DashScope)",
            BaseUrl = "https://dashscope.aliyuncs.com/compatible-mode/v1",
            Model = "qwen-plus",
            KeyEnv = "DASHSCOPE_API_KEY",
            Note = "使用 DashScope 的 OpenAI 兼容模式",
            Aliases = new[] { "dashscope", "tongyi", "aliyun", "阿里", "通义" }
        },
        new()
        {
            Id = "zhipu",
            Name = "智谱 GLM",
            BaseUrl = "https://open.bigmodel.cn/api/paas/v4",
            Model = "glm-4-plus",
            KeyEnv = "ZHIPU_API_KEY",
            Note = "注意路径是 /api/paas/v4",
            Aliases = new[] { "glm", "bigmodel", "智谱" }
        },
        new()
        {
            Id = "siliconflow",
            Name = "硅基流动 SiliconFlow",
            BaseUrl = "https://api.siliconflow.cn/v1",
            Model = "deepseek-ai/DeepSeek-V3",
            KeyEnv = "SILICONFLOW_API_KEY",
            Note = "聚合多家开源模型，模型名带斜杠",
            Aliases = new[] { "sf", "硅基" }
        },
        new()
        {
            Id = "ollama",
            Name = "Ollama (local)",
            BaseUrl = "http://localhost:11434/v1",
            Model = "llama3.1",
            KeyEnv = null,
            Note = "本地推理，Key 可留空",
            Aliases = new[] { "local" }
        },
        new()
        {
            Id = "lmstudio",
            Name = "LM Studio (local)",
            BaseUrl = "http://localhost:1234/v1",
            Model = "local-model",
            KeyEnv = null,
            Note = "本地推理，Key 可留空",
            Aliases = new[] { "lm-studio" }
        }
    };

    public static ProviderPreset? FindPreset(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var key = id.Trim().ToLowerInvariant();
        foreach (var p in Presets)
        {
            if (p.Id == key) return p;
            foreach (var a in p.Aliases)
                if (string.Equals(a.ToLowerInvariant(), key, StringComparison.Ordinal)) return p;
        }
        return null;
    }

    /// <summary>The active preset; unknown provider ids fall back to OpenAI.</summary>
    [JsonIgnore]
    public ProviderPreset Preset =>
        FindPreset(Provider) ?? Presets.First(p => p.Id == "openai");

    [JsonIgnore] public bool IsKnownProvider => FindPreset(Provider) is not null;

    [JsonIgnore] public bool BaseUrlIsCustom => !string.IsNullOrWhiteSpace(BaseUrl);

    [JsonIgnore] public bool ModelIsCustom => !string.IsNullOrWhiteSpace(Model);

    [JsonIgnore]
    public string EffectiveBaseUrl
    {
        get
        {
            var url = BaseUrlIsCustom ? BaseUrl.Trim() : Preset.BaseUrl;
            return url.TrimEnd('/');
        }
    }

    [JsonIgnore]
    public string EffectiveModel => ModelIsCustom ? Model.Trim() : Preset.Model;

    [JsonIgnore] public string DisplayEndpoint => $"{EffectiveBaseUrl}/chat/completions";

    /// <summary>True when the request should carry a thinking switch.</summary>
    [JsonIgnore] public bool SendsThinking => Preset.ThinkingSwitch && Thinking.HasValue;

    private static readonly JsonSerializerOptions Io = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string HomeDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".yuhei");

    public static string ConfigPath => Path.Combine(HomeDir, "config.json");

    public static string HistoryDir => Path.Combine(HomeDir, "history");

    public static AppConfig Load(string? providerOverride = null)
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

        // Provider: --provider flag > YUHEI_PROVIDER > config file.
        // Naming a provider resets endpoint/model to the preset; the environment
        // variables below can still pin them explicitly.
        var provider = providerOverride ?? Env("YUHEI_PROVIDER");
        if (!string.IsNullOrWhiteSpace(provider))
        {
            var preset = FindPreset(provider);
            if (preset is not null)
            {
                cfg.Provider = preset.Id;
                cfg.BaseUrl = "";
                cfg.Model = "";
            }
        }

        // Environment variables override the file.
        cfg.BaseUrl = Env("YUHEI_BASE_URL") ?? cfg.BaseUrl;
        cfg.Model = Env("YUHEI_MODEL") ?? cfg.Model;
        cfg.ApiKey = Env("YUHEI_API_KEY")
                     ?? (cfg.Preset.KeyEnv is { } keyEnv ? Env(keyEnv) : null)
                     ?? Env("OPENAI_API_KEY")
                     ?? cfg.ApiKey;
        if (double.TryParse(Env("YUHEI_TEMPERATURE"), out var t)) cfg.Temperature = t;
        if (bool.TryParse(Env("YUHEI_THINKING"), out var th)) cfg.Thinking = th;

        return cfg;
    }

    /// <summary>Switch provider and drop the per-provider overrides so presets apply.</summary>
    public bool SetProvider(string id)
    {
        var preset = FindPreset(id);
        if (preset is null) return false;

        Provider = preset.Id;
        BaseUrl = "";
        Model = "";
        return true;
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

    private static string? Env(string name)
    {
        var v = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(v) ? null : v;
    }
}
