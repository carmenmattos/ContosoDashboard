using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using ContosoDashboard.Services;
using Xunit;

namespace ContosoDashboard.Tests;

public class DocumentStorageTests
{
    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Testing";
    }

    [Fact]
    public async Task Write_Open_Delete_AndOrphanCleanup()
    {
        var temp = Path.Combine(Path.GetTempPath(), "document-storage-" + Guid.NewGuid());
        Directory.CreateDirectory(temp);
        var env = new TestEnvironment { ContentRootPath = temp };
        var storage = new DocumentStorageService(env, Options.Create(new DocumentStorageOptions { LocalApplicationDataDirectory = "documents" }));
        var key = Guid.NewGuid().ToString("N");
        await using (var source = new MemoryStream(new byte[] { 1, 2, 3 }))
            await storage.WriteAsync(key, source);
        await using (var read = await storage.OpenReadAsync(key))
        {
            Assert.NotNull(read);
            Assert.Equal(3, read!.Length);
        }
        Assert.True(await storage.DeleteAsync(key));
        Assert.Null(await storage.OpenReadAsync(key));
        Assert.True(await storage.DeleteAsync(key));
        Directory.Delete(temp, true);
    }

    [Fact]
    public async Task StorageKey_CannotEscapeConfiguredDirectory()
    {
        var temp = Path.Combine(Path.GetTempPath(), "document-storage-" + Guid.NewGuid());
        var storage = new DocumentStorageService(
            new TestEnvironment { ContentRootPath = temp },
            Options.Create(new DocumentStorageOptions { LocalApplicationDataDirectory = "documents" }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            storage.WriteAsync("../outside", new MemoryStream(new byte[] { 1 })));
        Assert.Null(await storage.OpenReadAsync("../outside"));
        Assert.False(await storage.DeleteAsync("../outside"));

        Directory.Delete(temp, true);
    }
}
