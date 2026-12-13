using System;
using System.Runtime.InteropServices;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Jan;

internal sealed class JanProvider : LocalAiProvider
{
    public JanProvider()
        : base(AiProviderCatalog.Preset("jan", "Jan", 1337, null, false, null, "JAN"),
            "https://jan.ai/download", OperatingSystem.IsLinux() && RuntimeInformation.ProcessArchitecture == Architecture.X64
                ? new ReleaseInstaller("jan", "janhq/jan", "_amd64.AppImage")
                : PackageInstaller.Native("Jan.Jan", "jan", cask: true))
    {
    }
}
