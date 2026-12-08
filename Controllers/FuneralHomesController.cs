using KABILIN.Data;
using KABILIN.Models;
using KABILIN.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KABILIN.Controllers
{
    [Authorize(Roles = AppRoles.Family)]
    public class FuneralHomesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IFileStorage _files;
        public FuneralHomesController(AppDbContext db, IFileStorage files) { _db = db; _files = files; }

        public async Task<IActionResult> Index(string? q, string? city)
        {
            var query = _db.FuneralHomes.AsNoTracking().Where(h => h.IsActive);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLower();
                query = query.Where(h => h.FuneralName.ToLower().Contains(term));
            }
            if (!string.IsNullOrWhiteSpace(city))
                query = query.Where(h => h.City == city);

            ViewData["Cities"] = await _db.FuneralHomes.AsNoTracking()
                .Where(h => h.IsActive && h.City != null && h.City != "")
                .Select(h => h.City!).Distinct().OrderBy(c => c).ToListAsync();
            ViewData["Query"] = q;
            ViewData["City"] = city;
            ViewData["TotalActive"] = await _db.FuneralHomes.CountAsync(h => h.IsActive);

            return View(await query.OrderBy(h => h.FuneralName).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var home = await _db.FuneralHomes.AsNoTracking().Include(h => h.Photos)
                .FirstOrDefaultAsync(h => h.FuneralID == id && h.IsActive);
            return home == null ? NotFound() : View(home);
        }

        // Images live outside wwwroot, so they are served through these authorised actions.
        public async Task<IActionResult> Logo(int id)
        {
            var stored = await _db.FuneralHomes.AsNoTracking().Where(h => h.FuneralID == id && h.IsActive)
                .Select(h => h.LogoFileName).FirstOrDefaultAsync();
            return ServeImage(stored);
        }

        public async Task<IActionResult> Photo(int id)
        {
            var stored = await _db.FuneralHomePhotos.AsNoTracking().Where(p => p.PhotoID == id && p.FuneralHome!.IsActive)
                .Select(p => p.StoredFileName).FirstOrDefaultAsync();
            return ServeImage(stored);
        }

        private IActionResult ServeImage(string? stored)
        {
            if (string.IsNullOrEmpty(stored)) return NotFound();
            var stream = _files.Open(stored);
            if (stream == null) return NotFound();
            Response.Headers.CacheControl = "private, max-age=86400";
            return File(stream, FileStorage.ContentTypeFor(stored));
        }
    }
}
