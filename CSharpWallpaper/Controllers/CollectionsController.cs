using CSharpWallpaper.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace CSharpWallpaper.Controllers
{
    [Route("[controller]")]
    public class CollectionsController(IWallpaperService wallpaperService) : Controller
    {
        [HttpPost("Select")]
        [ValidateAntiForgeryToken]
        public IActionResult Select([FromBody] string? imageUrl)
        {
            if (!wallpaperService.SaveSelectedWallpaper(imageUrl))
                return BadRequest(new { message = "The selected image is not available." });

            return Ok(new { success = true });
        }

        [HttpGet("")]
        public async Task<IActionResult> Collections(string? category)
        {
            ViewBag.ActivePage = "Collections";
            ViewBag.SelectedUrl = wallpaperService.GetSelectedWallpaper();

            if (string.IsNullOrWhiteSpace(category))
            {
                ViewBag.Title = "Все коллекции";
                var model = await wallpaperService.GetCategoriesModelAsync();
                return View(model);
            }

            ViewBag.Title = $"Коллекция: {category}";
            ViewBag.CurrentCategory = category;

            var categoryModel = await wallpaperService.GetCategoryItemsModelAsync(category);
            return View(categoryModel);
        }
    }
}
