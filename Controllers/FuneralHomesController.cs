using KABILIN.Data;
using KABILIN.Models;
using KABILIN.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KABILIN.Controllers
{
    public class FuneralHomesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IFileStorage _files;
        public FuneralHomesController(AppDbContext db, IFileStorage files) { _db = db; _files = files; }

        [Authorize(Roles = AppRoles.Family)]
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

        [Authorize(Roles = AppRoles.Family)]
        public async Task<IActionResult> Details(int id)
        {
            var home = await _db.FuneralHomes.AsNoTracking().Include(h => h.Images)
                .FirstOrDefaultAsync(h => h.FuneralID == id && h.IsActive);
            return home == null ? NotFound() : View(home);
        }

        // ---------- Picture files ----------
        // Pictures are stored outside wwwroot, so they are served here. Families can see pictures of
        // active funeral homes; administrators can see every picture (including archived homes).
        [Authorize(Roles = AppRoles.Family + "," + AppRoles.Admin)]
        public async Task<IActionResult> Image(int id)
        {
            var isAdmin = User.IsInRole(AppRoles.Admin);
            var img = await _db.FuneralHomeImages.AsNoTracking()
                .FirstOrDefaultAsync(i => i.ImageID == id && (isAdmin || i.FuneralHome!.IsActive));
            if (img == null) return NotFound();

            var stream = _files.Open(img.StoredFileName);
            if (stream == null) return NotFound();

            Response.Headers["Cache-Control"] = "private, max-age=86400";
            return File(stream, FileStorage.ContentTypeFor(img.StoredFileName));
        }
    }
}
