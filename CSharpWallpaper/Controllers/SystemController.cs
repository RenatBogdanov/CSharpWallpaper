using CSharpWallpaper.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.Versioning;
using System.Threading.Tasks;

namespace CSharpWallpaper.Controllers
{
    [Route("Installing")]
    public class SystemController(
        IWallpaperService wallpaperService,
        IFileSyncService fileSyncService,
        IWebHostEnvironment environment) : Controller
    {
        [HttpGet("")]
        [HttpGet("Installing")]
        public IActionResult Installing([FromQuery] string? imageUrl)
        {
            if (!string.IsNullOrWhiteSpace(imageUrl))
                wallpaperService.SaveSelectedWallpaper(imageUrl);

            var selectedUrl = wallpaperService.GetSelectedWallpaper();
            ViewBag.ActivePage = "Installing";
            ViewBag.ImageUrl = string.IsNullOrEmpty(selectedUrl) ? "none" : selectedUrl;
            ViewBag.CurrentWallpaperPath = OperatingSystem.IsWindows()
                ? wallpaperService.GetCurrentWallpaperPath()
                : "Доступно только в Windows";

            return View("Installing");
        }

        [HttpPost("Set")]
        [ValidateAntiForgeryToken]
        public IActionResult SetWallpaper([FromQuery] string? imageUrl)
        {
            if (!wallpaperService.SetWallpaper(imageUrl))
                return BadRequest("Не удалось установить обои. Проверьте файл и операционную систему.");

            return Ok(new { success = true });
        }

        [SupportedOSPlatform("windows")]
        [HttpGet("GetCurrentWallpaperImage")]
        public IActionResult GetCurrentWallpaperImage()
        {
            if (!OperatingSystem.IsWindows())
                return StatusCode(501, "This endpoint is only available on Windows.");

            var wallpaperPath = Registry.GetValue(
                @"HKEY_CURRENT_USER\Control Panel\Desktop",
                "WallPaper",
                null) as string;

            if (string.IsNullOrEmpty(wallpaperPath) || !System.IO.File.Exists(wallpaperPath))
            {
                wallpaperPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Themes\TranscodedWallpaper");
            }

            if (!string.IsNullOrEmpty(wallpaperPath) && System.IO.File.Exists(wallpaperPath))
                return PhysicalFile(wallpaperPath, "image/jpeg");

            return NotFound();
        }

        [HttpPost("FillDb")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FillDb()
        {
            // File synchronization changes the local database and is intentionally
            // restricted to a developer's local Development environment.
            if (!environment.IsDevelopment())
                return NotFound();

            var result = await fileSyncService.SyncWallpapers();
            return Content(
                $"Синхронизация завершена. Добавлено: {result.Added}; удалено: {result.Deleted}.");
        }
    }
}
