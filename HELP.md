# YuheiAI 使用手册 / Help

[简体中文](#简体中文) · [English](#english)

> 完整的命令、参数、配置与排错说明。
> Complete reference for commands, flags, configuration and troubleshooting.
>
> 版本 / Version: **1.0.0** · 最后更新 / Last updated: 2026-12-19

---

## 简体中文

### 一、30 秒上手

最省事：选一个服务商预设，给它一个 Key。下面是豆包（火山方舟）的写法：

```bash
export YUHEI_PROVIDER="doubao"         # 预设名，见第八节
export YUHEI_API_KEY="你的方舟 Key"     # 也可以直接 export ARK_API_KEY=...

yuhei                                  # 进入交互模式
```

完全手填也行（老写法仍然有效）：

```bash
export YUHEI_BASE_URL="https://api.openai.com/v1"
export YUHEI_MODEL="gpt-4o-mini"
export YUHEI_API_KEY="sk-..."

yuhei
```

输入一句话回车就是对话，输入 `/` 开头的就是命令，`/exit` 或 `Ctrl+D` 退出。

### 二、四种启动方式

| 用法 | 命令 | 说明 |
| --- | --- | --- |
| 交互模式 | `yuhei` | 连续多轮对话，带历史 |
| 一问一答 | `yuhei "用三句话解释递归"` | 答完即退出 |
| 管道输入 | `cat main.cs \| yuhei "帮我审一下"` | 把 stdin 整体当作问题 |
| 脚本会话 | `printf '/provider doubao\n/exit\n' \| yuhei --repl` | 强制走交互模式，可喂命令 |

### 三、命令行参数

| 参数 | 简写 | 作用 |
| --- | --- | --- |
| `--provider <id>` | — | 本次运行使用指定服务商预设（`doubao`、`openai`、`deepseek` 等） |
| `--model <名称>` | — | 本次运行覆盖模型 |
| `--list-providers` | — | 打印内置预设表后退出 |
| `--help` | `-h` | 打印用法、环境变量、命令列表 |
| `--version` | `-v` | 打印版本号后退出 |
| `--repl` | — | 即使 stdin 是管道，也强制进入交互模式 |
| `--no-color` | — | 关闭 ANSI 颜色（等同设置 `NO_COLOR=1`） |

`--provider` 也支持等号写法：`--provider=doubao`。无论哪种写法，它的值都不会被当成问题正文。

> 不加 `--repl` 时，只要 stdin 不是终端（被重定向或管道），程序就把输入整体当成一个问题，发一次请求后退出——这是为了 `cat file | yuhei "..."` 这种用法。

### 四、聊天内命令

| 命令 | 别名 | 示例 | 作用 |
| --- | --- | --- | --- |
| `/provider` | — | `/provider` | 列出所有服务商预设及当前选中项 |
| `/provider <id>` | — | `/provider doubao` | 切换服务商，同时换回该预设的地址与模型。**会写入配置文件** |
| `/new` | `/clear` | `/new` | 开一个新会话，旧会话自动存档 |
| `/model` | — | `/model deepseek-chat` | 切换模型；不带参数则显示当前模型。**会写入配置文件** |
| `/temp` | — | `/temp 0.3` | 设置温度，范围 0–2。**会写入配置文件** |
| `/save` | — | `/save` | 把当前会话存成 JSON |
| `/export` | — | `/export ~/chat.md` | 导出为 Markdown；不带路径则存到当前目录 |
| `/tokens` | — | `/tokens` | 粗略估算上下文长度（字符数 ÷ 4） |
| `/config` | — | `/config` | 显示配置路径、服务商、接口地址、模型、流式开关、对话轮数 |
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
| `YUHEI_PROVIDER` | `openai` | 服务商预设 id |
| `YUHEI_API_KEY` | 空 | 优先级最高的 Key；没设则读该预设的专用变量（如 `ARK_API_KEY`、`DEEPSEEK_API_KEY`），再退回 `OPENAI_API_KEY` |
| `YUHEI_BASE_URL` | 跟随预设 | 接口根地址，**不含** `/chat/completions` |
| `YUHEI_MODEL` | 跟随预设 | 模型名或方舟推理接入点 `ep-…` |
| `YUHEI_TEMPERATURE` | `0.7` | 采样温度 |
| `YUHEI_THINKING` | 未设置 | `true` / `false`：方舟深度思考开关，未设置则不发该字段 |
| `NO_COLOR` | 未设置 | 设为任意值即关闭颜色 |

优先级：**环境变量 > 配置文件 > 服务商预设**。

> 只要指定了服务商（`--provider` 或 `YUHEI_PROVIDER`），`baseUrl` 和 `model` 就会回到预设默认值；
> 想固定自己的地址/模型，再用 `YUHEI_BASE_URL` / `YUHEI_MODEL` 覆盖一次即可（环境变量最后生效）。

### 六、配置文件

路径：`~/.yuhei/config.json`（首次运行自动生成）

| 字段 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `provider` | string | `openai` | 服务商预设 id；未知值会退回 OpenAI 默认 |
| `baseUrl` | string | 空 | 接口根地址；**留空 = 跟随预设**，填写即覆盖 |
| `apiKey` | string | `""` | API Key |
| `model` | string | 空 | 模型名；**留空 = 跟随预设**，填写即覆盖 |
| `temperature` | number | `0.7` | 温度，0–2 |
| `maxTokens` | number | `2048` | 单次回复上限 |
| `systemPrompt` | string | `You are YuheiAI...` | 系统提示词，决定人设 |
| `stream` | bool | `true` | 是否流式输出；设为 `false` 走一次性返回 |
| `thinking` | bool / 缺省 | 缺省 | 仅方舟生效：`false` 关闭深度思考，`true` 打开，缺省则不发该字段 |

### 七、文件位置

```
~/.yuhei/
├── config.json              # 配置
└── history/
    └── 20261214-193742.json # 每次会话一个文件，文件名是启动时间
```

删掉整个 `~/.yuhei/` 目录即可恢复初始状态（**会丢失所有历史**）。

### 八、常见服务商配置

| 预设 id | 服务商 | `baseUrl` | 模型示例 |
| --- | --- | --- | --- |
| `doubao` | 豆包 / 火山方舟 | `https://ark.cn-beijing.volces.com/api/v3` | `doubao-seed-2-2-turbo-261215` |
| `openai` | OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| `deepseek` | DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| `moonshot` | Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| `qwen` | 通义千问 | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| `zhipu` | 智谱 GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4-plus` |
| `siliconflow` | 硅基流动 | `https://api.siliconflow.cn/v1` | `deepseek-ai/DeepSeek-V3` |
| `ollama` | Ollama（本地） | `http://localhost:11434/v1` | `llama3.1` |
| `lmstudio` | LM Studio（本地） | `http://localhost:1234/v1` | 你加载的模型 |

别名也能用：`ark` / `volc` / `豆包` → `doubao`，`gpt` → `openai`，`kimi` → `moonshot`，
`dashscope` / `tongyi` → `qwen`，`glm` → `zhipu`，`sf` → `siliconflow`。

### 九、报错对照

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| `HTTP 401 Unauthorized` | Key 错、过期，或没带 `Bearer` | 检查 `YUHEI_API_KEY` |
| 方舟 `401 ... API key format is incorrect` | 把别的平台的 Key 填给了方舟，或复制少了几位 | 去方舟控制台重新生成，`export ARK_API_KEY=...` |
| `HTTP 404 Not Found` | `baseUrl` 多了 `/chat/completions`，或域名写错 | 只填到 `/api/v3`（方舟）或 `/v1` |
| `HTTP 429 Too Many Requests` | 触发限流或余额不足 | 换模型、等一会儿或充值 |
| `HTTP 400 ... model not found` | 模型名写错，或没开通该模型 | 用控制台里的准确模型 ID / 接入点 `ep-…` |
| `HTTP 400 ... thinking` | 该模型不支持深度思考参数 | 把 `config.json` 的 `thinking` 删掉或设为 `null` |
| `No API key found.` | 没配 Key | 设环境变量或改 `config.json` |
| 输出卡住不动 | 服务商不支持 SSE | `config.json` 里 `"stream": false` |
| 方舟很久才出字、之后一口气刷出来 | 深度思考在跑，思维链不显示 | `"thinking": false` 或 `YUHEI_THINKING=false` |
| 中文变问号 | 终端编码不是 UTF-8 | `export LANG=zh_CN.UTF-8` |
| macOS 提示"无法验证开发者" | 下载的文件带了隔离标记 | `xattr -d com.apple.quarantine ./yuhei` |

---

## English

### 1. Quick start (30 seconds)

Pick a provider preset and give it a key — Doubao / Volcengine Ark here:

```bash
export YUHEI_PROVIDER="doubao"         # preset id, see section 8
export YUHEI_API_KEY="your-ark-key"     # or simply export ARK_API_KEY=...

yuhei                                  # start the interactive REPL
```

Spelling everything out still works, of course:

```bash
export YUHEI_BASE_URL="https://api.openai.com/v1"
export YUHEI_MODEL="gpt-4o-mini"
export YUHEI_API_KEY="sk-..."

yuhei
```

Type a sentence and press Enter to chat. Anything starting with `/` is a command.
Leave with `/exit` or `Ctrl+D`.

### 2. Four ways to run it

| Mode | Command | Notes |
| --- | --- | --- |
| Interactive | `yuhei` | Multi-turn conversation with history |
| One-shot | `yuhei "explain recursion in three sentences"` | Prints the answer and exits |
| Pipe | `cat main.cs \| yuhei "review this"` | Reads the whole of stdin as the prompt |
| Scripted | `printf '/provider doubao\n/exit\n' \| yuhei --repl` | Forces REPL mode so commands work from a pipe |

### 3. Command-line flags

| Flag | Short | Effect |
| --- | --- | --- |
| `--provider <id>` | — | Use a provider preset for this run (`doubao`, `openai`, `deepseek`, …) |
| `--model <name>` | — | Override the model for this run |
| `--list-providers` | — | Print the built-in preset table and exit |
| `--help` | `-h` | Print usage, environment variables and command list |
| `--version` | `-v` | Print the version and exit |
| `--repl` | — | Force interactive mode even when stdin is a pipe |
| `--no-color` | — | Disable ANSI colours (same as `NO_COLOR=1`) |

`--provider=doubao` works too. Either way the value is never treated as part of the prompt.

> Without `--repl`, a redirected or piped stdin is treated as a single prompt:
> the program asks once and exits. That is what makes `cat file | yuhei "..."` work.

### 4. In-chat commands

| Command | Aliases | Example | What it does |
| --- | --- | --- | --- |
| `/provider` | — | `/provider` | List every preset and mark the active one |
| `/provider <id>` | — | `/provider doubao` | Switch provider, resetting endpoint and model to the preset. **Persisted** |
| `/new` | `/clear` | `/new` | Start a fresh conversation; the old one is archived |
| `/model` | — | `/model deepseek-chat` | Switch model; no argument prints the current one. **Persisted** |
| `/temp` | — | `/temp 0.3` | Set temperature, 0–2. **Persisted** |
| `/save` | — | `/save` | Save the transcript as JSON |
| `/export` | — | `/export ~/chat.md` | Export as Markdown; default path is the current directory |
| `/tokens` | — | `/tokens` | Rough context estimate (characters ÷ 4) |
| `/config` | — | `/config` | Show config path, provider, endpoint, model, stream flag, turn count |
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
| `YUHEI_PROVIDER` | `openai` | Provider preset id |
| `YUHEI_API_KEY` | empty | Highest-priority key; falls back to the preset's own variable (`ARK_API_KEY`, `DEEPSEEK_API_KEY`, …) and then `OPENAI_API_KEY` |
| `YUHEI_BASE_URL` | preset value | API root, **without** `/chat/completions` |
| `YUHEI_MODEL` | preset value | Model name, or an Ark inference endpoint `ep-…` |
| `YUHEI_TEMPERATURE` | `0.7` | Sampling temperature |
| `YUHEI_THINKING` | unset | `true` / `false` — Ark deep-thinking switch; unset means the field is not sent |
| `NO_COLOR` | unset | Set to anything to disable colour |

Precedence: **environment variables > config file > provider preset**.

> Naming a provider (`--provider` or `YUHEI_PROVIDER`) resets `baseUrl` and `model` to the
> preset defaults. To pin your own values, override them with `YUHEI_BASE_URL` /
> `YUHEI_MODEL` — environment variables are applied last.

### 6. Config file

Location: `~/.yuhei/config.json` (created on first run)

| Field | Type | Default | Meaning |
| --- | --- | --- | --- |
| `provider` | string | `openai` | Provider preset id; unknown ids fall back to OpenAI |
| `baseUrl` | string | empty | API root; **empty = follow the preset**, a value overrides it |
| `apiKey` | string | `""` | API key |
| `model` | string | empty | Model name; **empty = follow the preset**, a value overrides it |
| `temperature` | number | `0.7` | Temperature, 0–2 |
| `maxTokens` | number | `2048` | Max tokens per reply |
| `systemPrompt` | string | `You are YuheiAI...` | System prompt / persona |
| `stream` | bool | `true` | Set to `false` for non-streaming providers |
| `thinking` | bool / absent | absent | Ark only: `false` disables deep thinking, `true` enables it, absent sends nothing |

### 7. Where things live

```
~/.yuhei/
├── config.json              # settings
└── history/
    └── 20261214-193742.json # one file per session, named after its start time
```

Delete `~/.yuhei/` to reset everything (**all history is lost**).

### 8. Provider cheat sheet

| Preset id | Provider | `baseUrl` | Sample model |
| --- | --- | --- | --- |
| `doubao` | Doubao / Volcengine Ark | `https://ark.cn-beijing.volces.com/api/v3` | `doubao-seed-2-2-turbo-261215` |
| `openai` | OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| `deepseek` | DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| `moonshot` | Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| `qwen` | Qwen (DashScope) | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| `zhipu` | Zhipu GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4-plus` |
| `siliconflow` | SiliconFlow | `https://api.siliconflow.cn/v1` | `deepseek-ai/DeepSeek-V3` |
| `ollama` | Ollama (local) | `http://localhost:11434/v1` | `llama3.1` |
| `lmstudio` | LM Studio (local) | `http://localhost:1234/v1` | whatever you loaded |

Aliases work as well: `ark` / `volc` / `豆包` → `doubao`, `gpt` → `openai`, `kimi` → `moonshot`,
`dashscope` / `tongyi` → `qwen`, `glm` → `zhipu`, `sf` → `siliconflow`.

### 9. Error reference

| Symptom | Cause | Fix |
| --- | --- | --- |
| `HTTP 401 Unauthorized` | Bad/expired key, or no `Bearer` header | Check `YUHEI_API_KEY` |
| Ark `401 ... API key format is incorrect` | Key belongs to another platform, or was truncated | Regenerate it in the Ark console, then `export ARK_API_KEY=...` |
| `HTTP 404 Not Found` | `baseUrl` includes `/chat/completions`, or wrong host | Stop at `/api/v3` (Ark) or `/v1` |
| `HTTP 429 Too Many Requests` | Rate limit or no credit | Switch model, wait, or top up |
| `HTTP 400 ... model not found` | Wrong model id, or the model is not activated | Copy the exact id / `ep-…` from the console |
| `HTTP 400 ... thinking` | Model rejects the deep-thinking field | Remove `thinking` from `config.json` or set it to `null` |
| `No API key found.` | No key configured | Set the env var or edit `config.json` |
| Output hangs | Provider does not support SSE | Set `"stream": false` |
| Long silence, then the whole answer at once | Deep thinking is running; the trace is hidden | `"thinking": false` or `YUHEI_THINKING=false` |
| Chinese text shows as `?` | Terminal is not UTF-8 | `export LANG=zh_CN.UTF-8` |
| macOS: "developer cannot be verified" | Quarantine flag on downloaded binary | `xattr -d com.apple.quarantine ./yuhei` |

---

MIT License · [Yuhei Studio](https://github.com/L20150917)
