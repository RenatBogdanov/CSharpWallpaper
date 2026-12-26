using CSharpWallpaper.Data;
using CSharpWallpaper.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CSharpWallpaper.Tests;

[TestClass]
public class WallpaperSelectionTests
{
    private string _testRoot = string.Empty;
    private string _webRoot = string.Empty;
    private AppDbContext _dbContext = null!;
    private DefaultHttpContext _httpContext = null!;
    private WallpaperService _service = null!;

    [TestInitialize]
    public void SetUp()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), $"wallpaper-tests-{Guid.NewGuid():N}");
        _webRoot = Path.Combine(_testRoot, "wwwroot");

        Directory.CreateDirectory(
            Path.Combine(_webRoot, "images", "wallpapers", "Nature"));

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _dbContext = new AppDbContext(options);
        _httpContext = new DefaultHttpContext();

        var accessor = new HttpContextAccessor
        {
            HttpContext = _httpContext
        };

        var environment = new TestWebHostEnvironment
        {
            WebRootPath = _webRoot,
            WebRootFileProvider = new PhysicalFileProvider(_webRoot),
            ContentRootPath = _testRoot,
            ContentRootFileProvider = new PhysicalFileProvider(_testRoot)
        };

        _service = new WallpaperService(_dbContext, accessor, environment);
    }

    [TestCleanup]
    public void TearDown()
    {
        _dbContext.Dispose();

        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    [TestMethod]
    public void Rejects_external_image_urls()
    {
        var result = _service.SaveSelectedWallpaper(
            "https://example.com/wallpaper.jpg");

        Assert.IsFalse(result);
        Assert.IsFalse(_httpContext.Response.Headers.ContainsKey("Set-Cookie"));
    }

    [TestMethod]
    public void Rejects_path_traversal_outside_wallpaper_directory()
    {
        var result = _service.SaveSelectedWallpaper(
            "/images/wallpapers/../outside.jpg");

        Assert.IsFalse(result);
        Assert.IsFalse(_httpContext.Response.Headers.ContainsKey("Set-Cookie"));
    }

    [TestMethod]
    public void Rejects_missing_local_image()
    {
        var result = _service.SaveSelectedWallpaper(
            "/images/wallpapers/Nature/missing.jpg");

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void Saves_existing_local_image_and_sets_cookie()
    {
        var imagePath = Path.Combine(
            _webRoot,
            "images",
            "wallpapers",
            "Nature",
            "sample.jpg");

        File.WriteAllBytes(imagePath, Array.Empty<byte>());

        var result = _service.SaveSelectedWallpaper(
            "/images/wallpapers/Nature/sample.jpg");

        Assert.IsTrue(result);
        Assert.IsTrue(
            _httpContext.Response.Headers["Set-Cookie"]
                .ToString()
                .Contains("LastSelectedWallpaper", StringComparison.Ordinal));
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "CSharpWallpaper.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
