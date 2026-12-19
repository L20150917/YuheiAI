using System.Text;

namespace YuheiAI;

public static class Program
{
    private const string Version = "1.0.0";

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
            Console.WriteLine($"YuheiAI {Version}");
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

        // --provider / --model are consumed as options, not as part of the prompt.
        var providerOption = TakeOption(argv, "--provider");
        var modelOption = TakeOption(argv, "--model");

        var listProviders = argv.Remove("--list-providers");

        AppConfig.EnsureTemplate();

        if (providerOption is not null && AppConfig.FindPreset(providerOption) is null)
        {
            Console.Error.WriteLine($"[yuhei] unknown provider: {providerOption}");
            _cfg = AppConfig.Load();
            PrintProviders();
            return 2;
        }

        _cfg = AppConfig.Load(providerOption);

        if (listProviders)
        {
            PrintProviders();
            return 0;
        }

        if (modelOption is not null) _cfg.Model = modelOption;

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

        if (!_cfg.IsKnownProvider)
            Console.WriteLine(Ui.Yellow($"  ⚠ Unknown provider \"{_cfg.Provider}\", using OpenAI defaults. See /provider."));

        if (string.IsNullOrWhiteSpace(_cfg.ApiKey) && _cfg.Preset.KeyEnv is null)
        {
            Console.WriteLine(Ui.Yellow("  ⚠ No API key found."));
            Console.WriteLine(Ui.Dim($"    Edit {AppConfig.ConfigPath}"));
            Console.WriteLine(Ui.Dim("    or set YUHEI_API_KEY / OPENAI_API_KEY."));
            Console.WriteLine();
        }
        else if (string.IsNullOrWhiteSpace(_cfg.ApiKey))
        {
            Console.WriteLine(Ui.Yellow($"  ⚠ No API key found for {_cfg.Preset.Name}."));
            Console.WriteLine(Ui.Dim($"    Set YUHEI_API_KEY or {_cfg.Preset.KeyEnv}, then restart."));
            Console.WriteLine();
        }

        await ReplAsync();
        return 0;
    }

    /// <summary>
    /// Removes an option from argv and returns its value.
    /// Accepts both "--provider doubao" and "--provider=doubao".
    /// </summary>
    private static string? TakeOption(List<string> argv, string name)
    {
        for (var i = 0; i < argv.Count; i++)
        {
            var a = argv[i];
            if (a.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < argv.Count && !argv[i + 1].StartsWith("-"))
                {
                    var v = argv[i + 1].Trim();
                    argv.RemoveRange(i, 2);
                    return v.Length == 0 ? null : v;
                }
                argv.RemoveAt(i);
                return null;
            }
            if (a.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
            {
                var v = a[(name.Length + 1)..].Trim();
                argv.RemoveAt(i);
                return v.Length == 0 ? null : v;
            }
        }
        return null;
    }

    private static void PrintUsage()
    {
        Console.WriteLine($"""
            YuheiAI {Version} — cross-platform AI chat client (C#/.NET)

            Usage:
              yuhei                      start interactive chat
              yuhei "your question"      ask once and exit
              echo "text" | yuhei        read the prompt from stdin
              yuhei --repl               force interactive mode (stdin is a pipe)
              yuhei --provider doubao    pick a provider preset for this run
              yuhei --provider doubao --model doubao-seed-2-2-turbo-261215 "..."
              yuhei --list-providers    print the built-in presets
              yuhei --no-color           disable ANSI colours
              yuhei --version            print version
              yuhei --help               this page

            Providers (built-in presets / 内置服务商预设):
              doubao      豆包 · 火山方舟 Ark        (aliases: ark, volc, 豆包)
              openai      OpenAI                     (aliases: gpt)
              deepseek    DeepSeek                   (alias: ds)
              moonshot    Moonshot / Kimi            (alias: kimi)
              qwen        通义千问 DashScope          (aliases: dashscope, tongyi)
              zhipu       智谱 GLM                   (alias: glm)
              siliconflow 硅基流动
              ollama      Ollama (local)
              lmstudio    LM Studio (local)

            Environment:
              YUHEI_PROVIDER             provider preset id (doubao, openai, …)
              YUHEI_API_KEY              API key (falls back to ARK_API_KEY /
                                         the preset's own key var / OPENAI_API_KEY)
              YUHEI_BASE_URL             override the endpoint
              YUHEI_MODEL                override the model
              YUHEI_TEMPERATURE          sampling temperature
              YUHEI_THINKING             true / false — deep-thinking switch (Doubao)

            Commands (inside the chat):
              /provider [id]  list presets, or switch provider (persisted)
              /new            start a fresh conversation      (/clear)
              /model <name>   switch model (persisted)
              /temp <0-2>     set temperature (persisted)
              /save           save the transcript (JSON)
              /export [path]  export the transcript (Markdown)
              /tokens         estimate context size
              /config         show current settings
              /help           list commands                   (/help)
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

            case "/provider":
                if (arg.Length == 0)
                {
                    PrintProviders();
                }
                else if (_cfg.SetProvider(arg))
                {
                    _cfg.Save();
                    Ui.Info($"provider → {_cfg.Preset.Id} ({_cfg.Preset.Name})");
                    Ui.Info($"endpoint → {_cfg.DisplayEndpoint}");
                    Ui.Info($"model → {_cfg.EffectiveModel}");
                    if (string.IsNullOrWhiteSpace(_cfg.ApiKey) && _cfg.Preset.KeyEnv is { } k)
                        Ui.Info($"key → set YUHEI_API_KEY or {k}");
                }
                else
                {
                    Ui.Error($"unknown provider: {arg}  (try /provider)");
                }
                return true;

            case "/model":
                if (arg.Length == 0)
                {
                    var from = _cfg.ModelIsCustom ? "custom" : $"preset {_cfg.Preset.Id}";
                    Ui.Info($"current model: {_cfg.EffectiveModel}  ({from})");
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
                Ui.Info($"provider: {_cfg.Provider}" +
                        (_cfg.IsKnownProvider ? $"  ({_cfg.Preset.Name})" : "  (unknown → OpenAI defaults)"));
                Ui.Info($"endpoint: {_cfg.DisplayEndpoint}" +
                        (_cfg.BaseUrlIsCustom ? "  (custom)" : "  (preset)"));
                Ui.Info($"model   : {_cfg.EffectiveModel}" +
                        (_cfg.ModelIsCustom ? "  (custom)" : "  (preset)"));
                Ui.Info($"stream  : {_cfg.Stream}");
                if (_cfg.Preset.ThinkingSwitch)
                    Ui.Info($"thinking: {(_cfg.Thinking?.ToString().ToLowerInvariant() ?? "auto")}");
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

    private static void PrintProviders()
    {
        Console.WriteLine();
        Console.WriteLine(Ui.Bold("  Provider presets"));
        foreach (var p in AppConfig.Presets)
        {
            var mark = p.Id == _cfg.Preset.Id ? Ui.Green("*") : " ";
            var key = p.KeyEnv is null ? "" : Ui.Dim($"  [key: {p.KeyEnv}]");
            Console.WriteLine($"  {mark} {Ui.Cyan(p.Id.PadRight(12))} {p.BaseUrl}{key}");
            Console.WriteLine($"    {Ui.Dim("→")} {p.Model}   {Ui.Dim(p.Note)}");
        }
        Console.WriteLine();
        Ui.Info("switch with /provider <id>  (persisted to config.json)");
    }

    private static void PrintCommands()
    {
        Console.WriteLine();
        Console.WriteLine(Ui.Bold("  Commands"));
        Console.WriteLine($"    {Ui.Cyan("/provider [id]")}  list or switch provider preset");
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
