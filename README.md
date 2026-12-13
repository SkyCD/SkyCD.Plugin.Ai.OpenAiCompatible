# OpenAI-Compatible Description Provider

Install **OpenAI-Compatible Description Provider** from the SkyCD Marketplace.

Build with .NET 10 and SkyCD `main` checked out at .host/SkyCD. Run dotnet test -c Release.

## Local provider installation

Open **Options → AI → AI provider** and select a provider to see its installation source and available actions.

- **Ollama and llama.cpp** use WinGet on Windows or Homebrew on macOS and Linux. **Jan** uses WinGet on Windows, Homebrew on macOS, or the official AppImage on x64 Linux.
- **Colibri and KoboldCpp** use verified portable GitHub releases on platforms with supported builds. SkyCD shows the installation directory after a successful operation.
- **LocalAI and vLLM** use Docker. The actions pull or remove the provider image. Use the linked provider instructions to configure and run a container, including the model and any GPU requirements.
- **Custom local OpenAI-compatible** connects to an endpoint you set up separately.
