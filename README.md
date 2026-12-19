# YuheiAI

**English** · [简体中文](#简体中文) · [📖 Full manual / 完整手册](HELP.md)

> A cross-platform AI chat client written in C# / .NET.
> One single-file binary for **macOS**, **Linux** and **Windows** — no runtime required.

<p>
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="C#" src="https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white">
  <img alt="platforms" src="https://img.shields.io/badge/platforms-macOS%20%7C%20Linux%20%7C%20Windows-4B5563">
  <img alt="license" src="https://img.shields.io/badge/license-MIT-blue">
</p>

---

## What is this?

YuheiAI is a terminal AI assistant written from scratch in C#. It talks to any
**OpenAI-compatible** endpoint (Doubao / Volcengine Ark, OpenAI, DeepSeek, Moonshot/Kimi,
Qwen/DashScope, Zhipu GLM, SiliconFlow, Ollama, vLLM, LM Studio, …), so you get one
consistent CLI across providers.

It is a **client + agent shell**, not a model trained from zero. The reasoning
comes from the model you point it at; YuheiAI handles the conversation loop,
streaming, history and cross-platform packaging.

## Features

- **Streaming output** — tokens appear as they are generated (SSE)
- **Zero dependency** — `System.Net.Http` + `System.Text.Json` only, no NuGet packages
- **Provider presets** — `--provider doubao` or `/provider kimi` swaps the endpoint *and*
  the default model in one word; 9 presets ship in the box
- **Any OpenAI-compatible API** — presets are a shortcut, you can always override the URL
- **Session history** — auto-saved to `~/.yuhei/history/`, exportable to Markdown
- **Single-file binaries** — self-contained builds for 4 platforms, ~33 MB each
- **Script friendly** — one-shot mode, stdin piping, `NO_COLOR` support
- **Cross-platform CI** — GitHub Actions builds every target on each push

## Install

### macOS / Linux (build from source)

```bash
git clone https://github.com/L20150917/YuheiAI.git
cd YuheiAI
chmod +x scripts/install.sh
./scripts/install.sh            # installs to ~/.local/bin/yuhei
```

Requires the .NET 8 SDK:

```bash
# macOS
brew install --cask dotnet-sdk

# Ubuntu / Debian
sudo apt install dotnet-sdk-8.0
```

### Prebuilt binaries

Download a `yuhei-<platform>.tar.gz` from
[Releases](https://github.com/L20150917/YuheiAI/releases), then:

```bash
tar -xzf yuhei-osx-arm64.tar.gz
chmod +x yuhei
sudo mv yuhei /usr/local/bin/
```

| Platform | RID | File |
| --- | --- | --- |
| macOS Apple Silicon | `osx-arm64` | `yuhei-osx-arm64.tar.gz` |
| macOS Intel | `osx-x64` | `yuhei-osx-x64.tar.gz` |
| Linux x64 | `linux-x64` | `yuhei-linux-x64.tar.gz` |
| Linux ARM64 | `linux-arm64` | `yuhei-linux-arm64.tar.gz` |

> On macOS you may need to clear the quarantine flag on first run:
> `xattr -d com.apple.quarantine ./yuhei`

## Configure

Settings resolve in this order: **environment variables → `~/.yuhei/config.json` → provider preset**.

The quickest way is to name a provider preset and give it a key:

```bash
export YUHEI_PROVIDER="doubao"     # doubao / openai / deepseek / moonshot / qwen /
                                   # zhipu / siliconflow / ollama / lmstudio
export YUHEI_API_KEY="..."         # or the provider's own variable, e.g. ARK_API_KEY
```

`yuhei --provider doubao` does the same thing for a single run, and `/provider` changes it
inside the chat. Naming a provider resets `baseUrl`/`model` to the preset defaults;
`YUHEI_BASE_URL` / `YUHEI_MODEL` can still pin them explicitly.

Or edit `~/.yuhei/config.json` (created on first run):

```json
{
  "provider": "doubao",
  "baseUrl": "",
  "apiKey": "",
  "model": "",
  "temperature": 0.7,
  "maxTokens": 2048,
  "systemPrompt": "You are YuheiAI, a concise and helpful assistant.",
  "stream": true
}
```

> An empty `baseUrl` or `model` means "follow the preset". Fill it in to override.

### Provider cheat sheet

| Preset id | Provider | `baseUrl` | Default `model` |
| --- | --- | --- | --- |
| `doubao` | 豆包 / 火山方舟 Ark | `https://ark.cn-beijing.volces.com/api/v3` | `doubao-seed-2-2-turbo-261215` |
| `openai` | OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| `deepseek` | DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| `moonshot` | Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| `qwen` | Qwen (DashScope compatible) | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| `zhipu` | Zhipu GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4-plus` |
| `siliconflow` | SiliconFlow | `https://api.siliconflow.cn/v1` | `deepseek-ai/DeepSeek-V3` |
| `ollama` | Ollama (local) | `http://localhost:11434/v1` | `llama3.1` |
| `lmstudio` | LM Studio (local) | `http://localhost:1234/v1` | `local-model` |

`yuhei --list-providers` prints the built-in table at any time.

### Doubao / 火山方舟

Doubao is served through Volcengine Ark, which exposes an OpenAI-compatible
`/chat/completions` endpoint — so YuheiAI can drive it with no extra code, and v1.0.0
ships a `doubao` preset that fills in the address for you.

1. Get an API key: [console.volcengine.com/ark](https://console.volcengine.com/ark) → API Key
2. Keep the endpoint `https://ark.cn-beijing.volces.com/api/v3` (already the preset default)
3. Pick a model: a public model id like `doubao-seed-2-2-turbo-261215`, or your own
   inference endpoint id `ep-xxxxxxxx`

```bash
export ARK_API_KEY="your-ark-key"

yuhei --provider doubao "用三句话介绍你自己"     # one-shot
yuhei --provider doubao                        # interactive
```

Inside the chat, `/model doubao-seed-2-1-pro-260628` or `/model ep-20261219-abcde`
switches model or points at your own endpoint.

> Deep-thinking models can stream a hidden reasoning trace before the answer, which
> looks like a long pause. Set `"thinking": false` in `config.json` (or
> `YUHEI_THINKING=false`) to switch it off — YuheiAI only sends the
> `thinking` field to Ark, other providers never see it.

## Usage

```bash
# interactive REPL
yuhei

# ask once
yuhei "explain async/await in C# in three sentences"

# pick another provider for one run
yuhei --provider deepseek "explain monads like I'm five"

# pipe a file in
cat Program.cs | yuhei "review this code"

# scripted session
printf '/provider kimi\n/model moonshot-v1-8k\n/exit\n' | yuhei --repl
```

### Commands

| Command | Description |
| --- | --- |
| `/provider [id]` | list presets, or switch provider (persisted) |
| `/new` | start a fresh conversation |
| `/model <name>` | switch model (persisted) |
| `/temp <0-2>` | set temperature (persisted) |
| `/save` | save transcript as JSON |
| `/export [path]` | export transcript as Markdown |
| `/tokens` | estimate context size |
| `/config` | show current settings |
| `/help` | list commands |
| `/exit` | save and quit (Ctrl+D works too) |

### Flags

| Flag | Description |
| --- | --- |
| `--provider <id>` | use a provider preset for this run |
| `--model <name>` | override the model for this run |
| `--list-providers` | print the built-in presets and exit |
| `--repl` | force interactive mode even when stdin is a pipe |
| `--no-color` | disable ANSI colours (also honours `NO_COLOR`) |
| `--version` | print version |
| `--help` | print usage |

## Build all platforms

```bash
./scripts/build.sh          # Linux + macOS, all four RIDs
./scripts/build.sh macos    # macOS only
./scripts/build.sh linux    # Linux only

# Windows / PowerShell
./scripts/build.ps1 -Target all
```

Output lands in `dist/<rid>/yuhei`. Every push also builds all four targets in
GitHub Actions; tagging `v1.0.0` publishes the archives as a release.

## Project layout

```
YuheiAI/
├── src/YuheiAI/
│   ├── Program.cs      # entry point, REPL, commands
│   ├── AiClient.cs     # OpenAI-compatible SSE streaming client
│   ├── Config.cs       # provider presets + config resolution
│   ├── Session.cs      # conversation state and history
│   └── Ui.cs           # terminal output helpers
├── scripts/
│   ├── build.sh        # build macOS + Linux binaries
│   ├── build.ps1       # same, for PowerShell
│   └── install.sh      # one-step install to ~/.local/bin
└── .github/workflows/build.yml
```

## FAQ

**Does it run offline?**
Yes — point `baseUrl` at a local Ollama or LM Studio instance. The model runs on
your machine; YuheiAI only speaks HTTP to it.

**Why is the binary 33 MB?**
Self-contained builds bundle the .NET runtime so end users need nothing
installed. For a smaller build, publish framework-dependent:

```bash
dotnet publish src/YuheiAI/YuheiAI.csproj -c Release -r linux-x64 --self-contained false
```

**Where is my data?**
`~/.yuhei/` — `config.json` plus `history/*.json`. Delete the folder to reset.

## License

MIT — see [LICENSE](LICENSE).

---

## 简体中文

> 完整的命令、参数与排错说明见 **[HELP.md](HELP.md)**。

> 一个用 **C# / .NET** 从零编写的跨平台 AI 对话客户端。
> 单文件二进制，**macOS**、**Linux**、**Windows** 都能直接跑，不需要装运行时。

### 这是什么

YuheiAI 是一个终端里的 AI 助手，代码全部用 C# 手写。它能连接任何
**兼容 OpenAI 协议**的服务（豆包 / 火山方舟、OpenAI、DeepSeek、Kimi、通义千问、
智谱 GLM、硅基流动、Ollama、vLLM、LM Studio 等），换供应商只要换一个预设名。

需要说明的是：**它是"客户端 + 对话外壳"，不是从零训练的大模型。**
推理能力来自你接入的模型，YuheiAI 负责对话循环、流式输出、历史记录和多平台打包。

### 功能

- **流式输出** —— 边生成边显示，不用等整段返回
- **零依赖** —— 只用 `System.Net.Http` 和 `System.Text.Json`，不引任何 NuGet 包
- **服务商预设** —— `--provider doubao`、`/provider kimi` 一句话同时换接口地址和默认模型，
  内置 9 个预设
- **协议通用** —— 任何 OpenAI 兼容接口都能接，预设只是快捷方式，地址仍可手改
- **会话历史** —— 自动存到 `~/.yuhei/history/`，可导出 Markdown
- **单文件二进制** —— 四个平台的自包含构建，每个约 33 MB
- **方便脚本化** —— 支持一问一答模式、管道输入、`NO_COLOR`
- **CI 全平台构建** —— 每次推送自动编译四个目标

### 安装

**macOS / Linux（从源码构建）**

```bash
git clone https://github.com/L20150917/YuheiAI.git
cd YuheiAI
chmod +x scripts/install.sh
./scripts/install.sh            # 安装到 ~/.local/bin/yuhei
```

需要 .NET 8 SDK：

```bash
# macOS
brew install --cask dotnet-sdk

# Ubuntu / Debian
sudo apt install dotnet-sdk-8.0
```

**下载预编译版本**

从 [Releases](https://github.com/L20150917/YuheiAI/releases) 下载对应的
`yuhei-<平台>.tar.gz`：

```bash
tar -xzf yuhei-osx-arm64.tar.gz
chmod +x yuhei
sudo mv yuhei /usr/local/bin/
```

| 平台 | RID | 文件 |
| --- | --- | --- |
| macOS 苹果芯片 | `osx-arm64` | `yuhei-osx-arm64.tar.gz` |
| macOS Intel | `osx-x64` | `yuhei-osx-x64.tar.gz` |
| Linux x64 | `linux-x64` | `yuhei-linux-x64.tar.gz` |
| Linux ARM64 | `linux-arm64` | `yuhei-linux-arm64.tar.gz` |

> macOS 首次运行若被拦截，执行：`xattr -d com.apple.quarantine ./yuhei`

### 配置

优先级：**环境变量 → `~/.yuhei/config.json` → 服务商预设**。

最省事的做法是选一个预设，再给它一个 Key：

```bash
export YUHEI_PROVIDER="doubao"     # doubao / openai / deepseek / moonshot / qwen /
                                   # zhipu / siliconflow / ollama / lmstudio
export YUHEI_API_KEY="..."         # 也可以用各家自己的变量名，例如 ARK_API_KEY
```

`yuhei --provider doubao` 是单次生效的写法，进入对话后可以用 `/provider` 切换。
**指定预设时 `baseUrl` 和 `model` 会回到预设默认值**；想固定自己的地址或模型，
用 `YUHEI_BASE_URL` / `YUHEI_MODEL` 再覆盖一次。

或者直接编辑首次运行生成的 `~/.yuhei/config.json`：

```json
{
  "provider": "doubao",
  "baseUrl": "",
  "apiKey": "",
  "model": "",
  "temperature": 0.7,
  "maxTokens": 2048,
  "systemPrompt": "你叫 YuheiAI，回答简洁准确。",
  "stream": true
}
```

> `baseUrl` 或 `model` 留空 = 跟随预设；填上就是覆盖。

**服务商预设对照**

| 预设 id | 服务商 | `baseUrl` | 默认模型 |
| --- | --- | --- | --- |
| `doubao` | 豆包 / 火山方舟 | `https://ark.cn-beijing.volces.com/api/v3` | `doubao-seed-2-2-turbo-261215` |
| `openai` | OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| `deepseek` | DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| `moonshot` | Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| `qwen` | 通义千问（兼容模式） | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| `zhipu` | 智谱 GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4-plus` |
| `siliconflow` | 硅基流动 | `https://api.siliconflow.cn/v1` | `deepseek-ai/DeepSeek-V3` |
| `ollama` | Ollama（本地） | `http://localhost:11434/v1` | `llama3.1` |
| `lmstudio` | LM Studio（本地） | `http://localhost:1234/v1` | `local-model` |

随时用 `yuhei --list-providers` 打印这张表。

### 豆包 / 火山方舟

豆包走的是火山方舟（Volcengine Ark），而方舟提供了**兼容 OpenAI** 的
`/chat/completions` 接口，所以 YuheiAI 不用改架构就能接，v1.0.0 里直接内置了
`doubao` 预设，把地址填好了。

1. 拿 Key：[console.volcengine.com/ark](https://console.volcengine.com/ark) → API Key
2. 地址保持 `https://ark.cn-beijing.volces.com/api/v3`（预设里已是这个）
3. 模型可以填公开模型名 `doubao-seed-2-2-turbo-261215`，也可以填自己控制台的
   推理接入点 `ep-xxxxxxxx`

```bash
export ARK_API_KEY="你的方舟 Key"

yuhei --provider doubao "用三句话介绍你自己"     # 一问一答
yuhei --provider doubao                        # 交互模式
```

进入对话后 `/model doubao-seed-2-1-pro-260628` 换模型，`/model ep-20261219-abcde`
换成自己的接入点。

> 带深度思考的模型会先输出一段不显示的思维链，看起来像"卡住了"。把
> `config.json` 里的 `"thinking"` 设成 `false`（或 `YUHEI_THINKING=false`）即可关掉；
> 这个 `thinking` 字段只会发给方舟，其他服务商不会收到。

### 用法

```bash
# 交互模式
yuhei

# 一问一答
yuhei "用三句话解释 C# 的 async/await"

# 单次指定服务商
yuhei --provider deepseek "用小学生能懂的话解释递归"

# 管道输入
cat Program.cs | yuhei "帮我审一下这段代码"

# 脚本化会话
printf '/provider kimi\n/model moonshot-v1-8k\n/exit\n' | yuhei --repl
```

**命令**

| 命令 | 说明 |
| --- | --- |
| `/provider [id]` | 列出预设，或切换服务商（会保存） |
| `/new` | 开新会话 |
| `/model <名称>` | 切换模型（会保存） |
| `/temp <0-2>` | 设置温度（会保存） |
| `/save` | 保存会话为 JSON |
| `/export [路径]` | 导出为 Markdown |
| `/tokens` | 估算上下文长度 |
| `/config` | 查看当前配置 |
| `/help` | 命令列表 |
| `/exit` | 保存并退出（Ctrl+D 也行） |

**参数**

| 参数 | 说明 |
| --- | --- |
| `--provider <id>` | 本次运行使用指定服务商预设 |
| `--model <名称>` | 本次运行覆盖模型 |
| `--list-providers` | 打印内置预设表后退出 |
| `--repl` | 强制进入交互模式（即使 stdin 是管道） |
| `--no-color` | 关闭 ANSI 颜色（也认 `NO_COLOR`） |
| `--version` | 显示版本 |
| `--help` | 显示帮助 |

### 构建全平台

```bash
./scripts/build.sh          # Linux + macOS 四个目标全打
./scripts/build.sh macos    # 只打 macOS
./scripts/build.sh linux    # 只打 Linux

# Windows / PowerShell
./scripts/build.ps1 -Target all
```

产物在 `dist/<rid>/yuhei`。每次推送 GitHub Actions 都会构建这四个目标；
打 `v1.0.0` 这类标签时会自动把压缩包发布到 Release。

### 目录结构

```
YuheiAI/
├── src/YuheiAI/
│   ├── Program.cs      # 入口、REPL、命令处理
│   ├── AiClient.cs     # OpenAI 兼容的流式客户端
│   ├── Config.cs       # 服务商预设 + 配置读取与持久化
│   ├── Session.cs      # 会话状态与历史
│   └── Ui.cs           # 终端输出
├── scripts/
│   ├── build.sh        # 构建 macOS + Linux 二进制
│   ├── build.ps1       # PowerShell 版
│   └── install.sh      # 一键安装到 ~/.local/bin
└── .github/workflows/build.yml
```

### 常见问题

**能离线用吗？**
可以。把 `baseUrl` 指向本地的 Ollama 或 LM Studio，模型跑在自己机器上，
YuheiAI 只负责发 HTTP 请求。

**为什么二进制有 33 MB？**
自包含构建把 .NET 运行时一起打进去了，终端用户不用装任何东西。想要小体积可以
发布成框架依赖版：

```bash
dotnet publish src/YuheiAI/YuheiAI.csproj -c Release -r linux-x64 --self-contained false
```

**数据存在哪？**
`~/.yuhei/` —— `config.json` 和 `history/*.json`。整个目录删掉即恢复初始状态。

### 许可证

MIT，详见 [LICENSE](LICENSE)。
