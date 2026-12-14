using System;
using System.Formats.Tar;
using System.IO;
using System.Text;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;
using Xunit;
using ZstdSharp;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Tests;

public sealed class ReleaseInstallerTests
{
    [Theory]
    [InlineData("-x64.zip", false)]
    [InlineData("-x64.tgz", true)]
    [InlineData("-x64.tar.zst", false)]
    public async Task VerifiedReleaseCanBeInstalledReplacedAndRemoved(string suffix, bool followNightlyTag)
    {
        var directory = Directory.CreateTempSubdirectory("skycd-release-test-");
        try
        {
            using var handler = new ReleaseHandler(suffix, followNightlyTag);
            using var http = new HttpClient(handler);
            var installer = new ReleaseInstaller("sample", "example/sample", suffix, http, followNightlyTag);
            var installedFile = Path.Combine(directory.FullName, "sample", "version.txt");
            var token = CancellationToken.None;

            Assert.Empty(await installer.DetectAsync(directory.FullName, token));
            Assert.Equal(0, await installer.RunAsync(ProviderOperation.Install, directory.FullName, token));
            var detected = Assert.Single(await installer.DetectAsync(directory.FullName, token));
            Assert.Equal(ProviderInstallationKind.Managed, detected.Kind);
            Assert.Equal(Path.GetDirectoryName(installedFile), detected.Location);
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
            Assert.Empty(await installer.DetectAsync(directory.FullName, token));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class ReleaseHandler(string suffix, bool followNightlyTag) : HttpMessageHandler
    {
        public string Version { get; set; } = "1";
        public bool ValidDigest { get; set; } = true;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath;
            if (followNightlyTag && path == "/repos/example/sample/releases/latest")
            {
                return Response(JsonContent.Create(new
                {
                    tag_name = "v1",
                    assets = new[] { new { name = "nightly-tag.txt" } }
                }));
            }

            if (followNightlyTag && path == "/example/sample/releases/download/v1/nightly-tag.txt")
            {
                return Response(new StringContent("b1234\n"));
            }

            var name = "sample" + suffix;
            var bytes = CreateArchive();
            var hash = ValidDigest ? Convert.ToHexString(SHA256.HashData(bytes)) : new string('0', 64);
            var expectedRelease = followNightlyTag ? "/repos/example/sample/releases/tags/b1234" : "/repos/example/sample/releases/latest";
            var tag = followNightlyTag ? "b1234" : "v" + Version;
            if (path == expectedRelease)
            {
                return Response(JsonContent.Create(new
                {
                    tag_name = tag,
                    assets = new[] { new { name, digest = "sha256:" + hash } }
                }));
            }

            Assert.Equal($"/example/sample/releases/download/{tag}/{name}", path);
            return Response(new ByteArrayContent(bytes));
        }

        private byte[] CreateArchive()
        {
            using var buffer = new MemoryStream();
            if (!suffix.EndsWith(".zip", StringComparison.Ordinal))
            {
                using Stream compressor = suffix.EndsWith(".zst", StringComparison.Ordinal)
                    ? new CompressionStream(buffer, leaveOpen: true)
                    : new GZipStream(buffer, CompressionMode.Compress, leaveOpen: true);
                using var tar = new TarWriter(compressor);
                using var content = new MemoryStream(Encoding.UTF8.GetBytes(Version));
                tar.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, "version.txt")
                {
                    DataStream = content,
                    ModificationTime = DateTimeOffset.UnixEpoch
                });
            }
            else
            {
                using var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true);
                using var writer = new StreamWriter(zip.CreateEntry("version.txt").Open());
                writer.Write(Version);
            }

            return buffer.ToArray();
        }

        private static Task<HttpResponseMessage> Response(HttpContent content) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
    }
}
