# YuheiAI 使用手册 / Help

[简体中文](#简体中文) · [English](#english)

> 完整的命令、参数、配置与排错说明。
> Complete reference for commands, flags, configuration and troubleshooting.
>
> 版本 / Version: **1.0.0** · 最后更新 / Last updated: 2026-12-14

---

## 简体中文

### 一、30 秒上手

```bash
export YUHEI_API_KEY="sk-..."          # 你的 API Key
export YUHEI_BASE_URL="https://api.openai.com/v1"
export YUHEI_MODEL="gpt-4o-mini"

yuhei                                  # 进入交互模式
```

输入一句话回车就是对话，输入 `/` 开头的就是命令，`/exit` 或 `Ctrl+D` 退出。

### 二、四种启动方式

| 用法 | 命令 | 说明 |
| --- | --- | --- |
| 交互模式 | `yuhei` | 连续多轮对话，带历史 |
| 一问一答 | `yuhei "用三句话解释递归"` | 答完即退出 |
| 管道输入 | `cat main.cs \| yuhei "帮我审一下"` | 把 stdin 整体当作问题 |
| 脚本会话 | `printf '/model gpt-4o\n/exit\n' \| yuhei --repl` | 强制走交互模式，可喂命令 |

### 三、命令行参数

| 参数 | 简写 | 作用 |
| --- | --- | --- |
| `--help` | `-h` | 打印用法、环境变量、命令列表 |
| `--version` | `-v` | 打印版本号后退出 |
| `--repl` | — | 即使 stdin 是管道，也强制进入交互模式 |
| `--no-color` | — | 关闭 ANSI 颜色（等同设置 `NO_COLOR=1`） |

> 不加 `--repl` 时，只要 stdin 不是终端（被重定向或管道），程序就把输入整体当成一个问题，发一次请求后退出——这是为了 `cat file | yuhei "..."` 这种用法。

### 四、聊天内命令

| 命令 | 别名 | 示例 | 作用 |
| --- | --- | --- | --- |
| `/new` | `/clear` | `/new` | 开一个新会话，旧会话自动存档 |
| `/model` | — | `/model deepseek-chat` | 切换模型；不带参数则显示当前模型。**会写入配置文件** |
| `/temp` | — | `/temp 0.3` | 设置温度，范围 0–2。**会写入配置文件** |
| `/save` | — | `/save` | 把当前会话存成 JSON |
| `/export` | — | `/export ~/chat.md` | 导出为 Markdown；不带路径则存到当前目录 |
| `/tokens` | — | `/tokens` | 粗略估算上下文长度（字符数 ÷ 4） |
| `/config` | — | `/config` | 显示配置文件路径、接口地址、模型、流式开关、对话轮数 |
| `/help` | `/?` | `/help` | 列出所有命令 |
| `/exit` | `/quit` `/q` | `/exit` | 保存会话并退出 |

**快捷键**

| 按键 | 作用 |
| --- | --- |
| `Ctrl+D` | 结束输入并退出（等价 `/exit`） |
| `Ctrl+C` | 中断当前这次请求，已问的那句会从历史里回滚掉 |

### 五、环境变量

| 变量 | 默认值 | 说明 |
| --- | --- | --- |
| `YUHEI_API_KEY` | 空 | API Key；没设则读 `OPENAI_API_KEY` |
| `YUHEI_BASE_URL` | `https://api.openai.com/v1` | 接口根地址，**不含** `/chat/completions` |
| `YUHEI_MODEL` | `gpt-4o-mini` | 模型名 |
| `YUHEI_TEMPERATURE` | `0.7` | 采样温度 |
| `NO_COLOR` | 未设置 | 设为任意值即关闭颜色 |

优先级：**环境变量 > 配置文件 > 内置默认值**。

### 六、配置文件

路径：`~/.yuhei/config.json`（首次运行自动生成）

| 字段 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `baseUrl` | string | `https://api.openai.com/v1` | 接口根地址 |
| `apiKey` | string | `""` | API Key |
| `model` | string | `gpt-4o-mini` | 模型名 |
| `temperature` | number | `0.7` | 温度，0–2 |
| `maxTokens` | number | `2048` | 单次回复上限 |
| `systemPrompt` | string | `You are YuheiAI...` | 系统提示词，决定人设 |
| `stream` | bool | `true` | 是否流式输出；设为 `false` 走一次性返回 |

### 七、文件位置

```
~/.yuhei/
├── config.json              # 配置
└── history/
    └── 20261214-193742.json # 每次会话一个文件，文件名是启动时间
```

删掉整个 `~/.yuhei/` 目录即可恢复初始状态（**会丢失所有历史**）。

### 八、常见服务商配置

| 服务商 | `baseUrl` | 模型示例 |
| --- | --- | --- |
| OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| 通义千问 | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| 智谱 GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4-plus` |
| Ollama（本地） | `http://localhost:11434/v1` | `llama3.1` |
| LM Studio（本地） | `http://localhost:1234/v1` | 你加载的模型 |

### 九、报错对照

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| `HTTP 401 Unauthorized` | Key 错、过期，或没带 `Bearer` | 检查 `YUHEI_API_KEY` |
| `HTTP 404 Not Found` | `baseUrl` 多了 `/chat/completions` | 只填到 `/v1` |
| `HTTP 429 Too Many Requests` | 触发限流或余额不足 | 换模型、等一会儿或充值 |
| `HTTP 400 ... model not found` | 模型名写错 | 用服务商文档里的准确 ID |
| `No API key found.` | 没配 Key | 设环境变量或改 `config.json` |
| 输出卡住不动 | 服务商不支持 SSE | `config.json` 里 `"stream": false` |
| 中文变问号 | 终端编码不是 UTF-8 | `export LANG=zh_CN.UTF-8` |
| macOS 提示"无法验证开发者" | 下载的文件带了隔离标记 | `xattr -d com.apple.quarantine ./yuhei` |

---

## English

### 1. Quick start (30 seconds)

```bash
export YUHEI_API_KEY="sk-..."          # your API key
export YUHEI_BASE_URL="https://api.openai.com/v1"
export YUHEI_MODEL="gpt-4o-mini"

yuhei                                  # start the interactive REPL
```

Type a sentence and press Enter to chat. Anything starting with `/` is a command.
Leave with `/exit` or `Ctrl+D`.

### 2. Four ways to run it

| Mode | Command | Notes |
| --- | --- | --- |
| Interactive | `yuhei` | Multi-turn conversation with history |
| One-shot | `yuhei "explain recursion in three sentences"` | Prints the answer and exits |
| Pipe | `cat main.cs \| yuhei "review this"` | Reads the whole of stdin as the prompt |
| Scripted | `printf '/model gpt-4o\n/exit\n' \| yuhei --repl` | Forces REPL mode so commands work from a pipe |

### 3. Command-line flags

| Flag | Short | Effect |
| --- | --- | --- |
| `--help` | `-h` | Print usage, environment variables and command list |
| `--version` | `-v` | Print the version and exit |
| `--repl` | — | Force interactive mode even when stdin is a pipe |
| `--no-color` | — | Disable ANSI colours (same as `NO_COLOR=1`) |

> Without `--repl`, a redirected or piped stdin is treated as a single prompt:
> the program asks once and exits. That is what makes `cat file | yuhei "..."` work.

### 4. In-chat commands

| Command | Aliases | Example | What it does |
| --- | --- | --- | --- |
| `/new` | `/clear` | `/new` | Start a fresh conversation; the old one is archived |
| `/model` | — | `/model deepseek-chat` | Switch model; no argument prints the current one. **Persisted** |
| `/temp` | — | `/temp 0.3` | Set temperature, 0–2. **Persisted** |
| `/save` | — | `/save` | Save the transcript as JSON |
| `/export` | — | `/export ~/chat.md` | Export as Markdown; default path is the current directory |
| `/tokens` | — | `/tokens` | Rough context estimate (characters ÷ 4) |
| `/config` | — | `/config` | Show config path, endpoint, model, stream flag, turn count |
| `/help` | `/?` | `/help` | List every command |
| `/exit` | `/quit` `/q` | `/exit` | Save and quit |

**Keyboard**

| Key | Effect |
| --- | --- |
| `Ctrl+D` | End input and quit (same as `/exit`) |
| `Ctrl+C` | Cancel the in-flight request; the unanswered turn is rolled back |

### 5. Environment variables

| Variable | Default | Meaning |
| --- | --- | --- |
| `YUHEI_API_KEY` | empty | API key; falls back to `OPENAI_API_KEY` |
| `YUHEI_BASE_URL` | `https://api.openai.com/v1` | API root, **without** `/chat/completions` |
| `YUHEI_MODEL` | `gpt-4o-mini` | Model name |
| `YUHEI_TEMPERATURE` | `0.7` | Sampling temperature |
| `NO_COLOR` | unset | Set to anything to disable colour |

Precedence: **environment variables > config file > built-in defaults**.

### 6. Config file

Location: `~/.yuhei/config.json` (created on first run)

| Field | Type | Default | Meaning |
| --- | --- | --- | --- |
| `baseUrl` | string | `https://api.openai.com/v1` | API root |
| `apiKey` | string | `""` | API key |
| `model` | string | `gpt-4o-mini` | Model name |
| `temperature` | number | `0.7` | Temperature, 0–2 |
| `maxTokens` | number | `2048` | Max tokens per reply |
| `systemPrompt` | string | `You are YuheiAI...` | System prompt / persona |
| `stream` | bool | `true` | Set to `false` for non-streaming providers |

### 7. Where things live

```
~/.yuhei/
├── config.json              # settings
└── history/
    └── 20261214-193742.json # one file per session, named after its start time
```

Delete `~/.yuhei/` to reset everything (**all history is lost**).

### 8. Provider cheat sheet

| Provider | `baseUrl` | Sample model |
| --- | --- | --- |
| OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| Qwen (DashScope) | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| Zhipu GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4-plus` |
| Ollama (local) | `http://localhost:11434/v1` | `llama3.1` |
| LM Studio (local) | `http://localhost:1234/v1` | whatever you loaded |

### 9. Error reference

| Symptom | Cause | Fix |
| --- | --- | --- |
| `HTTP 401 Unauthorized` | Bad/expired key, or no `Bearer` header | Check `YUHEI_API_KEY` |
| `HTTP 404 Not Found` | `baseUrl` includes `/chat/completions` | Stop at `/v1` |
| `HTTP 429 Too Many Requests` | Rate limit or no credit | Switch model, wait, or top up |
| `HTTP 400 ... model not found` | Wrong model id | Copy the exact id from the provider docs |
| `No API key found.` | No key configured | Set the env var or edit `config.json` |
| Output hangs | Provider does not support SSE | Set `"stream": false` |
| Chinese text shows as `?` | Terminal is not UTF-8 | `export LANG=zh_CN.UTF-8` |
| macOS: "developer cannot be verified" | Quarantine flag on downloaded binary | `xattr -d com.apple.quarantine ./yuhei` |

---

MIT License · [Yuhei Studio](https://github.com/L20150917)
