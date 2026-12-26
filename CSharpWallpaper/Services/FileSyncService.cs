using CSharpWallpaper.Data;
using CSharpWallpaper.Interfaces;
using CSharpWallpaper.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CSharpWallpaper.Services
{
    public class FileSyncService(AppDbContext context, IWebHostEnvironment env) : IFileSyncService
    {
        private static readonly HashSet<string> SupportedImageExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp" };

        public async Task<(int Added, int Deleted)> SyncWallpapers()
        {
            var rootPath = Path.Combine(env.WebRootPath, "images", "wallpapers");
            if (!Directory.Exists(rootPath))
                return (0, 0);

            var allDbWallpapers = await context.Wallpapers.ToListAsync();
            var existingUrls = allDbWallpapers
                .Select(w => w.ImageUrl)
                .ToHashSet(StringComparer.Ordinal);
            var diskUrls = new HashSet<string>(StringComparer.Ordinal);

            var addedCount = 0;

            foreach (var directory in Directory.EnumerateDirectories(rootPath))
            {
                var categoryName = Path.GetFileName(directory);

                foreach (var filePath in Directory.EnumerateFiles(directory))
                {
                    if (!SupportedImageExtensions.Contains(Path.GetExtension(filePath)))
                        continue;

                    var fileName = Path.GetFileName(filePath);
                    var webPath = $"/images/wallpapers/{categoryName}/{fileName}";
                    diskUrls.Add(webPath);

                    // HashSet.Add returns false when the URL is already present.
                    if (!existingUrls.Add(webPath))
                        continue;

                    context.Wallpapers.Add(new Wallpaper
                    {
                        Title = fileName,
                        ImageUrl = webPath,
                        Category = categoryName,
                        IsPopular = addedCount < 5
                    });

                    addedCount++;
                }
            }

            var toDelete = allDbWallpapers
                .Where(w => !diskUrls.Contains(w.ImageUrl))
                .ToList();

            if (toDelete.Count > 0)
                context.Wallpapers.RemoveRange(toDelete);

            await context.SaveChangesAsync();
            return (addedCount, toDelete.Count);
        }
    }
}
