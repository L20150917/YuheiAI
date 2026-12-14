using System.Text;

namespace YuheiAI;

public static class Program
{
    private static AppConfig _cfg = new();
    private static Session _session = new();
    private static readonly AiClient Client = new();

    public static async Task<int> Main(string[] args)
    {
        // --no-color / --version / --help
        var argv = new List<string>(args);
        if (argv.Remove("--no-color")) Ui.NoColor = true;

        if (argv.Contains("--version") || argv.Contains("-v"))
        {
            Console.WriteLine("YuheiAI 1.0.0");
            return 0;
        }
        if (argv.Contains("--help") || argv.Contains("-h"))
        {
            PrintUsage();
            return 0;
        }

        // --repl forces interactive mode even when stdin is a pipe
        // (useful for scripted sessions: printf '/help\n/exit\n' | yuhei --repl)
        var forceRepl = argv.Remove("--repl");

        AppConfig.EnsureTemplate();
        _cfg = AppConfig.Load();
        _session = new Session(_cfg.SystemPrompt);

        // One-shot mode:  yuhei "explain async/await"
        var question = string.Join(' ', argv.Where(a => !a.StartsWith("--"))).Trim();
        if (string.IsNullOrEmpty(question) && !forceRepl && Console.IsInputRedirected)
            question = (Console.In.ReadToEnd() ?? "").Trim();

        if (!string.IsNullOrEmpty(question))
        {
            await OneShotAsync(question);
            return 0;
        }

        Ui.Banner(_cfg);

        if (string.IsNullOrWhiteSpace(_cfg.ApiKey))
        {
            Console.WriteLine(Ui.Yellow("  ⚠ No API key found."));
            Console.WriteLine(Ui.Dim($"    Edit {AppConfig.ConfigPath}"));
            Console.WriteLine(Ui.Dim("    or set YUHEI_API_KEY / OPENAI_API_KEY."));
            Console.WriteLine();
        }

        await ReplAsync();
        return 0;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
            YuheiAI — cross-platform AI chat client (C#/.NET)

            Usage:
              yuhei                      start interactive chat
              yuhei "your question"      ask once and exit
              echo "text" | yuhei        read the prompt from stdin
              yuhei --repl               force interactive mode (stdin is a pipe)
              yuhei --no-color           disable ANSI colours
              yuhei --version            print version
              yuhei --help               this page

            Environment:
              YUHEI_API_KEY              API key (falls back to OPENAI_API_KEY)
              YUHEI_BASE_URL             OpenAI-compatible endpoint
              YUHEI_MODEL                model name
              YUHEI_TEMPERATURE          sampling temperature

            Commands (inside the chat):
              /new            start a fresh conversation      (/clear)
              /model <name>   switch model (persisted)
              /temp <0-2>     set temperature (persisted)
              /save           save the transcript (JSON)
              /export [path]  export the transcript (Markdown)
              /tokens         estimate context size
              /config         show current settings
              /help           list commands                   (/?) 
              /exit           save and quit                   (/quit, /q; Ctrl+D)

            Files:
              ~/.yuhei/config.json       settings
              ~/.yuhei/history/*.json    one file per session

            Full manual in Chinese and English / 中英文完整手册:
              HELP.md  (https://github.com/L20150917/YuheiAI/blob/main/HELP.md)
            """);
    }

    private static async Task OneShotAsync(string prompt)
    {
        _session.Add(ChatMessage.User(prompt));
        try
        {
            var reply = _cfg.Stream
                ? await Ui.StreamReplyAsync(Client.StreamAsync(_cfg, _session.Messages))
                : await Ui.StreamReplyAsync(Single(await Client.CompleteAsync(_cfg, _session.Messages)));

            var text = reply.Length > 0
                ? reply
                : await Client.CompleteAsync(_cfg, _session.Messages);

            if (Console.IsOutputRedirected) return; // already printed
            _session.Save();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[yuhei] {ex.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static async IAsyncEnumerable<string> Single(string s)
    {
        yield return s;
        await Task.CompletedTask;
    }

    private static async Task ReplAsync()
    {
        while (true)
        {
            Console.Write(Ui.Magenta("you › "));
            var line = Console.ReadLine();
            if (line is null) break; // Ctrl+D

            line = line.Trim();
            if (line.Length == 0) continue;

            if (line.StartsWith('/'))
            {
                if (!HandleCommand(line)) break;
                continue;
            }

            _session.Add(ChatMessage.User(line));
            try
            {
                string reply;
                if (_cfg.Stream)
                {
                    reply = await Ui.StreamReplyAsync(Client.StreamAsync(_cfg, _session.Messages));
                }
                else
                {
                    var text = await Client.CompleteAsync(_cfg, _session.Messages);
                    reply = text;
                    Console.WriteLine(Ui.Green("YuheiAI › ") + text);
                    Console.WriteLine();
                }
                _session.Add(ChatMessage.Assistant(reply));
            }
            catch (OperationCanceledException)
            {
                Ui.Info("cancelled");
                _session.Messages.RemoveAt(_session.Messages.Count - 1);
            }
            catch (Exception ex)
            {
                Ui.Error(ex.Message);
                // Roll back the unanswered user turn so the history stays valid.
                if (_session.Messages.Count > 0 &&
                    _session.Messages[^1].Role == "user")
                    _session.Messages.RemoveAt(_session.Messages.Count - 1);
            }
        }
    }

    /// <summary>Returns false when the loop should exit.</summary>
    private static bool HandleCommand(string line)
    {
        var parts = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var cmd = parts[0].ToLowerInvariant();
        var arg = parts.Length > 1 ? parts[1].Trim() : "";

        switch (cmd)
        {
            case "/exit":
            case "/quit":
            case "/q":
                _session.Save();
                Console.WriteLine(Ui.Dim($"  saved → {Path.Combine(AppConfig.HistoryDir, _session.Id + ".json")}"));
                return false;

            case "/help":
            case "/?":
                PrintCommands();
                return true;

            case "/new":
            case "/clear":
                _session.Save();
                _session = new Session(_cfg.SystemPrompt);
                Ui.Info("new conversation started");
                return true;

            case "/model":
                if (arg.Length == 0)
                {
                    Ui.Info($"current model: {_cfg.Model}");
                }
                else
                {
                    _cfg.Model = arg;
                    _cfg.Save();
                    Ui.Info($"model → {arg}");
                }
                return true;

            case "/temp":
                if (double.TryParse(arg, out var t) && t is >= 0 and <= 2)
                {
                    _cfg.Temperature = t;
                    _cfg.Save();
                    Ui.Info($"temperature → {t}");
                }
                else Ui.Error("usage: /temp 0.0 – 2.0");
                return true;

            case "/save":
                _session.Save();
                Ui.Info($"saved → {Path.Combine(AppConfig.HistoryDir, _session.Id + ".json")}");
                return true;

            case "/export":
                var outPath = arg.Length > 0
                    ? arg
                    : Path.Combine(Environment.CurrentDirectory, $"yuhei-{_session.Id}.md");
                File.WriteAllText(outPath, _session.ToMarkdown(), new UTF8Encoding(false));
                Ui.Info($"exported → {outPath}");
                return true;

            case "/config":
                Ui.Info($"file    : {AppConfig.ConfigPath}");
                Ui.Info($"endpoint: {_cfg.DisplayEndpoint}");
                Ui.Info($"model   : {_cfg.Model}");
                Ui.Info($"stream  : {_cfg.Stream}");
                Ui.Info($"turns   : {_session.TurnCount}");
                return true;

            case "/tokens":
                // Rough estimate: ~4 characters per token for mixed CJK/Latin text.
                var chars = _session.Messages.Sum(m => m.Content.Length);
                Ui.Info($"≈{chars} chars, ≈{chars / 4} tokens in context");
                return true;

            default:
                Ui.Error($"unknown command: {cmd}  (try /help)");
                return true;
        }
    }

    private static void PrintCommands()
    {
        Console.WriteLine();
        Console.WriteLine(Ui.Bold("  Commands"));
        Console.WriteLine($"    {Ui.Cyan("/new")}            start a fresh conversation");
        Console.WriteLine($"    {Ui.Cyan("/model <name>")}   switch model");
        Console.WriteLine($"    {Ui.Cyan("/temp <0-2>")}     set temperature");
        Console.WriteLine($"    {Ui.Cyan("/save")}           save the transcript (JSON)");
        Console.WriteLine($"    {Ui.Cyan("/export [path]")}  export the transcript (Markdown)");
        Console.WriteLine($"    {Ui.Cyan("/tokens")}         estimate context size");
        Console.WriteLine($"    {Ui.Cyan("/config")}         show current settings");
        Console.WriteLine($"    {Ui.Cyan("/help")}           show this list");
        Console.WriteLine($"    {Ui.Cyan("/exit")}           save and quit  (Ctrl+D also works)");
        Console.WriteLine();
    }
}
