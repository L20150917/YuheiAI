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
**OpenAI-compatible** endpoint (OpenAI, DeepSeek, Moonshot/Kimi, Qwen/DashScope,
Ollama, vLLM, LM Studio, …), so you get one consistent CLI across providers.

It is a **client + agent shell**, not a model trained from zero. The reasoning
comes from the model you point it at; YuheiAI handles the conversation loop,
streaming, history and cross-platform packaging.

## Features

- **Streaming output** — tokens appear as they are generated (SSE)
- **Zero dependency** — `System.Net.Http` + `System.Text.Json` only, no NuGet packages
- **Any OpenAI-compatible API** — swap providers by changing two config values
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

Settings resolve in this order: **environment variables → `~/.yuhei/config.json` → defaults**.

```bash
export YUHEI_API_KEY="sk-..."
export YUHEI_BASE_URL="https://api.openai.com/v1"
export YUHEI_MODEL="gpt-4o-mini"
```

or edit `~/.yuhei/config.json` (created on first run):

```json
{
  "baseUrl": "https://api.openai.com/v1",
  "apiKey": "sk-...",
  "model": "gpt-4o-mini",
  "temperature": 0.7,
  "maxTokens": 2048,
  "systemPrompt": "You are YuheiAI, a concise and helpful assistant.",
  "stream": true
}
```

### Provider cheat sheet

| Provider | `baseUrl` | Sample `model` |
| --- | --- | --- |
| OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| Qwen (compatible mode) | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| Ollama (local) | `http://localhost:11434/v1` | `llama3.1` |
| LM Studio (local) | `http://localhost:1234/v1` | whatever you loaded |

## Usage

```bash
# interactive REPL
yuhei

# ask once
yuhei "explain async/await in C# in three sentences"

# pipe a file in
cat Program.cs | yuhei "review this code"

# scripted session
printf '/model gpt-4o\n/exit\n' | yuhei --repl
```

### Commands

| Command | Description |
| --- | --- |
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
│   ├── Config.cs       # config resolution + persistence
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
**兼容 OpenAI 协议**的服务（OpenAI、DeepSeek、Kimi、通义千问、Ollama、vLLM、LM Studio 等），
换供应商只要改两个配置项。

需要说明的是：**它是"客户端 + 对话外壳"，不是从零训练的大模型。**
推理能力来自你接入的模型，YuheiAI 负责对话循环、流式输出、历史记录和多平台打包。

### 功能

- **流式输出** —— 边生成边显示，不用等整段返回
- **零依赖** —— 只用 `System.Net.Http` 和 `System.Text.Json`，不引任何 NuGet 包
- **协议通用** —— 任何 OpenAI 兼容接口都能接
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

优先级：**环境变量 → `~/.yuhei/config.json` → 内置默认值**。

```bash
export YUHEI_API_KEY="sk-..."
export YUHEI_BASE_URL="https://api.openai.com/v1"
export YUHEI_MODEL="gpt-4o-mini"
```

或者直接编辑首次运行生成的 `~/.yuhei/config.json`：

```json
{
  "baseUrl": "https://api.deepseek.com/v1",
  "apiKey": "sk-...",
  "model": "deepseek-chat",
  "temperature": 0.7,
  "maxTokens": 2048,
  "systemPrompt": "你叫 YuheiAI，回答简洁准确。",
  "stream": true
}
```

**常用服务商对照**

| 服务商 | `baseUrl` | 模型示例 |
| --- | --- | --- |
| OpenAI | `https://api.openai.com/v1` | `gpt-4o-mini` |
| DeepSeek | `https://api.deepseek.com/v1` | `deepseek-chat` |
| Moonshot / Kimi | `https://api.moonshot.cn/v1` | `moonshot-v1-8k` |
| 通义千问（兼容模式） | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-plus` |
| Ollama（本地） | `http://localhost:11434/v1` | `llama3.1` |
| LM Studio（本地） | `http://localhost:1234/v1` | 你加载的模型 |

### 用法

```bash
# 交互模式
yuhei

# 一问一答
yuhei "用三句话解释 C# 的 async/await"

# 管道输入
cat Program.cs | yuhei "帮我审一下这段代码"

# 脚本化会话
printf '/model gpt-4o\n/exit\n' | yuhei --repl
```

**命令**

| 命令 | 说明 |
| --- | --- |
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
│   ├── Config.cs       # 配置读取与持久化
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
