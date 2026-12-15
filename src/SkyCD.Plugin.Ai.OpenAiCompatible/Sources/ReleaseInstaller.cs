using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using ZstdSharp;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal sealed class ReleaseInstaller(string providerId, string repository, string assetSuffix, HttpClient? httpClient = null,
    bool followNightlyTag = false) : IProviderInstaller
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public string Name => "GitHub Releases";

    public Task<IReadOnlyList<ProviderInstallationInfo>> DetectAsync(string root, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var location = Path.Combine(root, providerId);
        IReadOnlyList<ProviderInstallationInfo> installations = Directory.Exists(location)
            ? [new(ProviderInstallationKind.Managed, location)]
            : [];
        return Task.FromResult(installations);
    }

    public async Task<int> RunAsync(ProviderOperation operation, string root, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(root);
        var destination = Path.Combine(root, providerId);
        using var installationLock = File.Open(destination + ".lock", FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None);
        var backup = destination + ".backup";
        if (Directory.Exists(backup))
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(backup, recursive: true);
            }
            else
            {
                Directory.Move(backup, destination);
            }
        }

        if (operation == ProviderOperation.Uninstall)
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }

            return 0;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromMinutes(30));
        var token = deadline.Token;

        var stage = Directory.CreateDirectory(Path.Combine(root, providerId + ".stage-" + Guid.NewGuid()));
        try
        {
            var http = httpClient ?? Http;
            var payload = stage.CreateSubdirectory("payload").FullName;
            var release = await GetReleaseAsync(http, "latest", token);
            if (followNightlyTag && release?.Assets.Any(item => item.Name == "nightly-tag.txt") == true)
            {
                var tag = (await http.GetStringAsync(DownloadUrl(release.Tag, "nightly-tag.txt"), token)).Trim();
                if (tag.Length < 2 || tag[0] != 'b' || !tag[1..].All(char.IsAsciiDigit))
                {
                    throw new ProviderReleaseInvalidException();
                }

                release = await GetReleaseAsync(http, $"tags/{tag}", token);
            }

            var asset = release?.Assets.SingleOrDefault(item =>
                item.Name.EndsWith(assetSuffix, StringComparison.Ordinal));
            if (asset?.Digest is not { Length: 71 } digest || !digest.StartsWith("sha256:", StringComparison.Ordinal))
            {
                throw new ProviderReleaseInvalidException();
            }

            var archive = Path.Combine(stage.FullName, "download");
            var url = DownloadUrl(release!.Tag, asset.Name);
            using (var download = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token))
            {
                download.EnsureSuccessStatusCode();
                await using var target = File.Create(archive);
                await download.Content.CopyToAsync(target, token);
            }

            await using (var file = File.OpenRead(archive))
            {
                var hash = await SHA256.HashDataAsync(file, token);
                if (!Convert.ToHexString(hash).Equals(digest[7..], StringComparison.OrdinalIgnoreCase))
                {
                    throw new ProviderReleaseInvalidException();
                }
            }

            if (asset.Name.EndsWith(".tar.zst", StringComparison.Ordinal))
            {
                await using var file = File.OpenRead(archive);
                await using var decompressor = new DecompressionStream(file);
                await TarFile.ExtractToDirectoryAsync(decompressor, payload, overwriteFiles: false, token);
            }
            else if (asset.Name.EndsWith(".zip", StringComparison.Ordinal))
            {
                await ZipFile.ExtractToDirectoryAsync(archive, payload, token);
            }
            else if (asset.Name.EndsWith(".tar.gz", StringComparison.Ordinal) ||
                     asset.Name.EndsWith(".tgz", StringComparison.Ordinal))
            {
                await using var file = File.OpenRead(archive);
                await using var gzip = new GZipStream(file, CompressionMode.Decompress);
                await TarFile.ExtractToDirectoryAsync(gzip, payload, overwriteFiles: false, token);
            }
            else
            {
                var executable = Path.Combine(payload, Path.GetFileName(asset.Name));
                File.Move(archive, executable);
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite |
                        UnixFileMode.UserExecute);
                }
            }

            token.ThrowIfCancellationRequested();
            if (Directory.Exists(destination))
            {
                Directory.Move(destination, backup);
            }

            try
            {
                Directory.Move(payload, destination);
            }
            catch
            {
                if (Directory.Exists(backup))
                {
                    Directory.Move(backup, destination);
                }

                throw;
            }

            if (Directory.Exists(backup))
            {
                Directory.Delete(backup, recursive: true);
            }

            return 0;
        }
        catch (ZstdException)
        {
            throw new ProviderReleaseInvalidException();
        }
        finally
        {
            stage.Delete(recursive: true);
        }
    }

    private async Task<Release?> GetReleaseAsync(HttpClient http, string reference, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://api.github.com/repos/{repository}/releases/{reference}");
        request.Headers.UserAgent.ParseAdd("SkyCD-Ai-Provider");
        using var response = await http.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Release>(cancellationToken: token);
    }

    private string DownloadUrl(string tag, string asset) =>
        $"https://github.com/{repository}/releases/download/" +
        $"{Uri.EscapeDataString(tag)}/{Uri.EscapeDataString(asset)}";

    private sealed record Release(
        [property: JsonPropertyName("tag_name")] string Tag,
        ReleaseAsset[] Assets);

    private sealed record ReleaseAsset(string Name, string? Digest);
}
