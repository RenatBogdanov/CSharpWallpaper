using CSharpWallpaper.Data;
using CSharpWallpaper.Interfaces;
using CSharpWallpaper.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;

namespace CSharpWallpaper.Services
{
    public class WallpaperService(
        AppDbContext context,
        IHttpContextAccessor httpContextAccessor,
        IWebHostEnvironment env) : IWallpaperService
    {
        private static readonly HashSet<string> SupportedImageExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp" };

        public async Task<WallpaperCollectionViewModel> GetMainPageModelAsync()
        {
            var randomCards = await context.Wallpapers
                .AsNoTracking()
                .OrderBy(w => EF.Functions.Random())
                .Take(12)
                .Select(w => new SimpleImageCardViewModel
                {
                    ImageUrl = w.ImageUrl,
                    AltText = w.Title,
                    ClickUrl = "/Installing?imageUrl=" + Uri.EscapeDataString(w.ImageUrl)
                })
                .ToListAsync();

            var categoryCards = await GetCategoryCardsAsync(4);

            return new WallpaperCollectionViewModel
            {
                SimpleCards = randomCards,
                ImageTextCards = categoryCards
            };
        }

        public async Task<WallpaperCollectionViewModel> GetCategoriesModelAsync()
        {
            var categoryCards = await GetCategoryCardsAsync();

            return new WallpaperCollectionViewModel
            {
                ImageTextCards = categoryCards
            };
        }

        private async Task<List<ImageTextCardViewModel>> GetCategoryCardsAsync(int limit = int.MaxValue)
        {
            // Load only the two fields needed, then build category cards in memory.
            // This avoids running one additional database query for every category.
            var wallpaperRows = await context.Wallpapers
                .AsNoTracking()
                .OrderBy(w => w.Category)
                .ThenBy(w => w.Id)
                .Select(w => new { w.Category, w.ImageUrl })
                .ToListAsync();

            return wallpaperRows
                .GroupBy(w => w.Category)
                .OrderBy(group => group.Key)
                .Take(limit)
                .Select(group => new ImageTextCardViewModel
                {
                    ImageUrl = group.First().ImageUrl,
                    Title = group.Key ?? "Общие",
                    Description = $"Смотреть коллекцию {group.Key}",
                    ClickUrl = "/Collections?category=" +
                        Uri.EscapeDataString(group.Key ?? string.Empty)
                })
                .ToList();
        }

        public async Task<WallpaperCollectionViewModel> GetCategoryItemsModelAsync(string category)
        {
            var cards = await context.Wallpapers
                .AsNoTracking()
                .Where(w => w.Category == category)
                .OrderBy(w => w.Title)
                .Select(w => new SimpleImageCardViewModel
                {
                    ImageUrl = w.ImageUrl,
                    AltText = w.Title,
                    ClickUrl = "#"
                })
                .ToListAsync();

            return new WallpaperCollectionViewModel
            {
                SimpleCards = cards
            };
        }

        public bool SaveSelectedWallpaper(string? imageUrl)
        {
            if (!TryResolveWallpaperPath(imageUrl, out _, out var canonicalUrl))
                return false;

            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null)
                return false;

            var options = new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(7),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = httpContext.Request.IsHttps
            };

            httpContext.Response.Cookies.Append("LastSelectedWallpaper", canonicalUrl, options);
            return true;
        }

        public string GetSelectedWallpaper()
        {
            return httpContextAccessor.HttpContext?.Request.Cookies["LastSelectedWallpaper"] ?? string.Empty;
        }

        [SupportedOSPlatform("windows")]
        public string GetCurrentWallpaperPath()
        {
            if (!OperatingSystem.IsWindows())
                return string.Empty;

            return Registry.GetValue(
                @"HKEY_CURRENT_USER\Control Panel\Desktop",
                "WallPaper",
                null) as string ?? string.Empty;
        }

        public bool SetWallpaper(string? imageUrl)
        {
            var selectedUrl = string.IsNullOrWhiteSpace(imageUrl)
                ? GetSelectedWallpaper()
                : imageUrl;

            if (!TryResolveWallpaperPath(selectedUrl, out var fullPath, out _))
                return false;

            if (!OperatingSystem.IsWindows())
                return false;

            return SetWindowsWallpaper(fullPath);
        }

        private bool TryResolveWallpaperPath(
            string? imageUrl,
            out string fullPath,
            out string canonicalUrl)
        {
            fullPath = string.Empty;
            canonicalUrl = string.Empty;

            if (string.IsNullOrWhiteSpace(imageUrl))
                return false;

            // Normalize root-relative paths before checking for URI schemes.
            // Otherwise a leading slash can be misidentified as an absolute file URI.
            var candidate = imageUrl.Trim().Replace('\\', '/').TrimStart('/');

            // Only local paths under wwwroot/images/wallpapers are accepted.
            if (candidate.Contains('?') ||
                candidate.Contains('#') ||
                Uri.TryCreate(candidate, UriKind.Absolute, out _))
            {
                return false;
            }

            const string allowedPrefix = "images/wallpapers/";

            if (!candidate.StartsWith(allowedPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var extension = Path.GetExtension(candidate);
            if (!SupportedImageExtensions.Contains(extension))
                return false;

            var webRootPath = env.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRootPath))
                return false;

            var wallpaperRoot = Path.GetFullPath(
                Path.Combine(webRootPath, "images", "wallpapers"));
            var candidatePath = Path.GetFullPath(
                Path.Combine(webRootPath, candidate.Replace('/', Path.DirectorySeparatorChar)));

            var wallpaperRootPrefix = wallpaperRoot + Path.DirectorySeparatorChar;
            var pathComparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            if (!candidatePath.StartsWith(wallpaperRootPrefix, pathComparison))
                return false;

            if (!File.Exists(candidatePath))
                return false;

            fullPath = candidatePath;
            canonicalUrl = "/" + candidate;
            return true;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(
            int uAction,
            int uParam,
            string lpvParam,
            int fuWinIni);

        [SupportedOSPlatform("windows")]
        private static bool SetWindowsWallpaper(string fullPath)
        {
            const int SPI_SETDESKWALLPAPER = 20;
            const int SPIF_UPDATEINIFILE = 0x01;
            const int SPIF_SENDWININICHANGE = 0x02;

            return SystemParametersInfo(
                SPI_SETDESKWALLPAPER,
                0,
                fullPath,
                SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
        }
    }
}
