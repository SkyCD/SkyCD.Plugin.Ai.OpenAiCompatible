[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/plugin-tests.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/actions/workflows/plugin-tests.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# OpenAI-Compatible AI

SkyCD can describe your media, translate text and check content with AI. An AI provider is the
service that does that work, and this plugin is where you pick one. A provider can be a program on
your own computer, which keeps your library on your machine, or an online service that gives you an
API key to prove you are allowed to use it. Most providers accept the same request format that
[OpenAI](https://openai.com) made common, so one settings page covers
[Ollama](https://ollama.com), [llama.cpp](https://github.com/ggml-org/llama.cpp),
[Jan](https://jan.ai), [KoboldCpp](https://github.com/LostRuins/koboldcpp),
[Colibri](https://github.com/JustVugg/colibri), [LocalAI](https://localai.io) and
[vLLM](https://vllm.ai), along with any other service that follows that format. The provider picker
groups them under **Local servers**, **Cloud providers** (OpenAI, Azure OpenAI, Anthropic, Google
Gemini, DeepSeek, Groq, OpenRouter, Mistral AI, xAI and more) and **Others**.

![The OpenAI-compatible providers page in the SkyCD options window](.github/images/SkyCD.Plugin.Ai.OpenAiCompatible-options.png)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "OpenAI-Compatible AI" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Ai.OpenAiCompatible.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/releases). A `.nupkg`
   file is a ZIP archive.
2. Extract it and copy everything from its `lib/net10.0` folder into a new folder under your SkyCD
   plugin folder (set under **Options → Plugins → Plugin folder**). Keep the plugin `.dll`, its
   `.deps.json` and the bundled library `.dll` files together in that folder, because the plugin
   loads them at runtime.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

Older versions are listed on the same releases page.

## Quick start

1. Open **Options → Artificial Intelligence (AI) → OpenAI-compatible providers**.
2. Leave **Provider** on **Ollama**. The page fills in `http`, `127.0.0.1`, port `11434` and model
   `llama3.2`, and **Endpoint** shows the full address `http://127.0.0.1:11434/v1`.
3. If the program is not on your computer yet, press **Detect** to look for a copy SkyCD already
   manages, a program installed somewhere else on your computer, or a matching Docker container or
   image. Press **Install** to download one SkyCD manages, and **Installation source** to open the
   provider's own setup page.
4. Press **Start server** to launch the local program. Only [Ollama](https://ollama.com) and
   [Colibri](https://github.com/JustVugg/colibri) can be started from here; other providers you start
   yourself.
5. Press **Check connection**. The status line under the fields reports the result, and **Model**
   fills with the models that provider offers. A failed check adds a red message box with the reason.
   The **↻** button reloads the model list later.
6. Pick a model, or type the name of one the provider knows, then press **Save**. Saving is what
   switches the provider on.
7. SkyCD's AI features now list the model as a choice named after the provider and the model, for
   example `Ollama · llama3.2`.

To connect a service you set up yourself, choose **Custom local OpenAI-compatible**, set **Source** to
`https` when the service needs encryption, type its host name in **Address**, and paste the API key it
issued.

To use a hosted service, choose one under **Cloud providers**. The page fills in the provider's
address, port, API base path, default model and API-key help link. Paste your API key and the model
list loads automatically; pick a model and press **Save**. Cloud providers with an unusual endpoint
or authentication header are declared in the same place as the presets; see
[docs/cloud-providers.md](docs/cloud-providers.md) for the catalog schema and how to add or remove a
provider.

## Configuration

Every setting lives on **Options → Artificial Intelligence (AI) → OpenAI-compatible providers**.

- **Provider**: the program or service you connect to. Each choice brings its own default address,
  port and model, so switching provider resets those fields.
- **Detect**, **Install**, **Update**, **Uninstall**: manage a copy of the provider that SkyCD
  downloads and keeps in its own folder. [Ollama](https://ollama.com),
  [llama.cpp](https://github.com/ggml-org/llama.cpp), [Jan](https://jan.ai),
  [KoboldCpp](https://github.com/LostRuins/koboldcpp) and [Colibri](https://github.com/JustVugg/colibri)
  come from their release pages; [LocalAI](https://localai.io) and [vLLM](https://vllm.ai) arrive as
  Docker images, so Docker has to be installed and running. A managed download is not offered for
  every provider and system combination; where none exists the install buttons stay disabled and
  **Installation source** takes you to the provider's own page.
- **Installation source**: a link to the provider's download page or setup instructions. Docker-based
  providers need the container started by hand, and the link explains the model and GPU settings.
- **Source** and **Port**: `http` or `https`, and the TCP port the service listens on.
- **Address**: the host name or IP address, without a protocol, port or path.
- **Endpoint**: read-only. It combines the connection fields with the selected provider's API base
  path, for example `/v1` or Azure OpenAI's `/openai/v1`.
- **API key**: the password the service gave you, sent with every request. Leave it empty for a
  program on your own computer, which does not check it. Providers that use keys show a help link
  that opens the page explaining where to get one. For cloud providers, entering or updating the key
  reloads the model list automatically; the list is cached briefly and **↻** forces a refresh.
- **Model**: the model name sent with each request. Type any name, or take one from the list the
  provider reports.
- **Resize large images to 448 × 448**: shrinks cached image previews before they are sent, which
  keeps image questions inside what most providers accept. On by default; turn it off when you want
  the original pixels sent.
- **Check connection**: contacts the provider, loads its model list, and reports either success or
  the reason it failed in plain words.
- **Start server**: launches [Ollama](https://ollama.com) or [Colibri](https://github.com/JustVugg/colibri)
  locally, and only appears for those two.
- **Save** and **Cancel**: the options window buttons at the bottom. Save checks the values, stores
  them and turns the provider on. Cancel throws the edits away.

Until you save, SkyCD has no AI model to offer and its AI features report "Configure and enable the
AI provider in Options." When the address is wrong or the program is not running, the status line
reads "The AI provider could not be reached.", and the AI features report the same message.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible/issues).
- To add a feature or a provider, fork the repository and open a pull request against `main`.
- Development setup: the .NET SDK version pinned by `global.json`; check out
  [SkyCD](https://github.com/SkyCD/SkyCD) at `main` under `.host/SkyCD` (or point the MSBuild
  property `SkyCDHostRoot` at that checkout); restore requires access to the SkyCD GitHub Packages
  feed.
- Build and test: `dotnet build SkyCD.Plugin.Ai.OpenAiCompatible.slnx -c Release` and
  `dotnet test SkyCD.Plugin.Ai.OpenAiCompatible.slnx -c Release --no-build`.

Licenses for the bundled third-party libraries
ship next to the plugin files as `ZstdSharp.NOTICE.txt`, `DryIoc.NOTICE.txt`,
`LobeIcons.NOTICE.txt` and `LobeIcons.LICENSE.txt`.