using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.Provider.Exceptions;
using SkyCD.Plugin.Ai.Provider.Sources;
using Xunit;

namespace SkyCD.Plugin.Ai.Provider.Tests;

public sealed class ReleaseInstallerTests
{
    [Fact]
    public async Task VerifiedReleaseCanBeInstalledReplacedAndRemoved()
    {
        var directory = Directory.CreateTempSubdirectory("skycd-release-test-");
        try
        {
            using var handler = new ReleaseHandler();
            using var http = new HttpClient(handler);
            var installer = new ReleaseInstaller("sample", "example/sample", "-x64.zip", http);
            var installedFile = Path.Combine(directory.FullName, "sample", "version.txt");
            var token = CancellationToken.None;

            Assert.Equal(0, await installer.RunAsync(ProviderOperation.Install, directory.FullName, token));
            Assert.Equal("1", await File.ReadAllTextAsync(installedFile, token));

            handler.Version = "2";
            handler.ValidDigest = false;
            await Assert.ThrowsAsync<ProviderReleaseInvalidException>(
                () => installer.RunAsync(ProviderOperation.Update, directory.FullName, token));
            Assert.Equal("1", await File.ReadAllTextAsync(installedFile, token));

            handler.ValidDigest = true;
            Assert.Equal(0, await installer.RunAsync(ProviderOperation.Update, directory.FullName, token));
            Assert.Equal("2", await File.ReadAllTextAsync(installedFile, token));

            Assert.Equal(0, await installer.RunAsync(ProviderOperation.Uninstall, directory.FullName, token));
            Assert.False(File.Exists(installedFile));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class ReleaseHandler : HttpMessageHandler
    {
        public string Version { get; set; } = "1";
        public bool ValidDigest { get; set; } = true;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            using (var writer = new StreamWriter(zip.CreateEntry("version.txt").Open()))
            {
                writer.Write(Version);
            }

            var bytes = buffer.ToArray();
            var hash = ValidDigest ? Convert.ToHexString(SHA256.HashData(bytes)) : new string('0', 64);
            HttpContent content = request.RequestUri?.Host == "api.github.com"
                ? JsonContent.Create(new
                {
                    tag_name = "v" + Version,
                    assets = new[] { new { name = "sample-x64.zip", digest = "sha256:" + hash } }
                })
                : new ByteArrayContent(bytes);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
