using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YuheiAI;

public sealed class ChatMessage
{
    [JsonPropertyName("role")] public string Role { get; set; } = "user";
    [JsonPropertyName("content")] public string Content { get; set; } = "";

    public static ChatMessage System(string c) => new() { Role = "system", Content = c };
    public static ChatMessage User(string c) => new() { Role = "user", Content = c };
    public static ChatMessage Assistant(string c) => new() { Role = "assistant", Content = c };
}

/// <summary>
/// Minimal OpenAI-compatible chat client (works with Doubao/Ark, OpenAI, DeepSeek,
/// Moonshot, Qwen/DashScope compatible mode, Ollama, vLLM, LM Studio, etc.).
/// </summary>
public sealed class AiClient : IDisposable
{
    private readonly HttpClient _http;

    public AiClient()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    }

    private sealed class RequestBody
    {
        [JsonPropertyName("model")] public string Model { get; set; } = "";
        [JsonPropertyName("messages")] public List<ChatMessage> Messages { get; set; } = new();
        [JsonPropertyName("temperature")] public double Temperature { get; set; }
        [JsonPropertyName("max_tokens")] public int MaxTokens { get; set; }
        [JsonPropertyName("stream")] public bool Stream { get; set; }

        // Only emitted for providers that understand it (Doubao / Volcengine Ark).
        [JsonPropertyName("thinking")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ThinkingSwitch? Thinking { get; set; }
    }

    private sealed class ThinkingSwitch
    {
        [JsonPropertyName("type")] public string Type { get; init; } = "disabled";
    }

    private sealed class StreamChunk
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
        [JsonPropertyName("error")] public ApiError? Error { get; set; }
    }

    private sealed class Choice
    {
        [JsonPropertyName("delta")] public Delta? Delta { get; set; }
        [JsonPropertyName("finish_reason")] public string? FinishReason { get; set; }
    }

    private sealed class Delta
    {
        [JsonPropertyName("content")] public string? Content { get; set; }

        // Deep-thinking models stream their chain of thought here; we skip it.
        [JsonPropertyName("reasoning_content")] public string? ReasoningContent { get; set; }
    }

    private sealed class ApiError
    {
        [JsonPropertyName("message")] public string? Message { get; set; }
    }

    private HttpRequestMessage BuildRequest(AppConfig cfg, List<ChatMessage> messages, bool stream)
    {
        var body = new RequestBody
        {
            Model = cfg.EffectiveModel,
            Messages = messages,
            Temperature = cfg.Temperature,
            MaxTokens = cfg.MaxTokens,
            Stream = stream
        };

        if (cfg.SendsThinking)
            body.Thinking = new ThinkingSwitch { Type = cfg.Thinking == true ? "enabled" : "disabled" };

        var req = new HttpRequestMessage(HttpMethod.Post, cfg.DisplayEndpoint)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrWhiteSpace(cfg.ApiKey))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.ApiKey);

        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(
            stream ? "text/event-stream" : "application/json"));

        return req;
    }

    /// <summary>Stream assistant tokens as they arrive (SSE).</summary>
    public async IAsyncEnumerable<string> StreamAsync(
        AppConfig cfg,
        List<ChatMessage> messages,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        using var req = BuildRequest(cfg, messages, stream: true);
        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}: {Trim(err)}");
        }

        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        while (!reader.EndOfStream)
        {
            ct.ThrowIfCancellationRequested();

            var line = await reader.ReadLineAsync(ct);
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;

            var payload = line[5..].Trim();
            if (payload == "[DONE]") yield break;

            StreamChunk? chunk = null;
            try { chunk = JsonSerializer.Deserialize<StreamChunk>(payload); }
            catch (JsonException) { /* keep-alive or partial frame */ }

            if (chunk?.Error?.Message is { Length: > 0 } em)
                throw new InvalidOperationException(em);

            var delta = chunk?.Choices?.FirstOrDefault()?.Delta?.Content;
            if (!string.IsNullOrEmpty(delta)) yield return delta;
        }
    }

    /// <summary>Non-streaming fallback for providers that do not support SSE.</summary>
    public async Task<string> CompleteAsync(
        AppConfig cfg,
        List<ChatMessage> messages,
        CancellationToken ct = default)
    {
        using var req = BuildRequest(cfg, messages, stream: false);
        using var resp = await _http.SendAsync(req, ct);
        var json = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException($"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}: {Trim(json)}");

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("error", out var e) &&
            e.TryGetProperty("message", out var m))
            throw new InvalidOperationException(m.GetString() ?? "unknown API error");

        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "";
    }

    private static string Trim(string s) => s.Length <= 400 ? s : s[..400] + "…";

    public void Dispose() => _http.Dispose();
}
