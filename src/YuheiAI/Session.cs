using System.Text;
using System.Text.Json;

namespace YuheiAI;

/// <summary>A single conversation, persisted as JSONL-free single-file JSON.</summary>
public sealed class Session
{
    public string Id { get; init; } = DateTime.Now.ToString("yyyyMMdd-HHmmss");
    public List<ChatMessage> Messages { get; } = new();
    public int TurnCount => Messages.Count(m => m.Role == "user");

    public Session(string? systemPrompt = null)
    {
        if (!string.IsNullOrWhiteSpace(systemPrompt))
            Messages.Add(ChatMessage.System(systemPrompt));
    }

    public void Add(ChatMessage m) => Messages.Add(m);

    /// <summary>Drop everything except the system prompt.</summary>
    public void Clear()
    {
        var sys = Messages.FirstOrDefault(m => m.Role == "system");
        Messages.Clear();
        if (sys is not null) Messages.Add(sys);
    }

    public void Save(string? path = null)
    {
        try
        {
            Directory.CreateDirectory(AppConfig.HistoryDir);
            var file = path ?? Path.Combine(AppConfig.HistoryDir, $"{Id}.json");
            var json = JsonSerializer.Serialize(Messages, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            File.WriteAllText(file, json);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[yuhei] save failed: {ex.Message}");
        }
    }

    /// <summary>Render the transcript as Markdown, for piping into a file.</summary>
    public string ToMarkdown(string title = "YuheiAI Conversation")
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {title}").AppendLine();
        sb.AppendLine($"_Session: {Id}_").AppendLine();
        foreach (var m in Messages.Where(m => m.Role != "system"))
        {
            var who = m.Role == "user" ? "You" : "YuheiAI";
            sb.AppendLine($"**{who}:**").AppendLine().AppendLine(m.Content).AppendLine();
        }
        return sb.ToString();
    }
}
