# OpenAI-Compatible AI Provider

Install **OpenAI-Compatible AI Provider** from the SkyCD Marketplace.
nThe configured model is available to AI Media Descriptions, Translation, and AI Content Filtering.

Build with .NET 10 and SkyCD `main` checked out at .host/SkyCD. Run dotnet test -c Release.

## Local provider installation

Open **Options → AI → AI provider** and select a provider to see its installation source and available actions. **Detect** checks for SkyCD-managed copies, executables on PATH and in known application folders, and matching Docker containers or images. It reports configuration when available, such as Ollama’s host setting in the current environment or Docker port mappings.

- **Ollama, llama.cpp, Colibri, KoboldCpp, and Jan** use verified upstream releases extracted into a SkyCD-managed folder on supported platforms. The installation location appears after a successful operation.
- Ollama ships standalone archives for Windows, Linux, and macOS. **Start server** prefers the copy installed by SkyCD. Ollama's model directory is separate from the managed application files.
- llama.cpp uses the CPU or macOS build linked by its stable release. Jan has managed installs on x64 Linux and macOS. On Windows, use the linked Jan download page for manual setup.
- **LocalAI and vLLM** use Docker. The actions pull or remove the provider image. Use the linked provider instructions to configure and run a container, including the model and any GPU requirements.
- **Custom local OpenAI-compatible** connects to an endpoint you set up separately.
