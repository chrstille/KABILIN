using KABILIN.Data;
using KABILIN.Models;
using KABILIN.Services;
using KABILIN.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KABILIN.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/FuneralHomes")]
    public class AdminFuneralHomesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IActivityLogger _log;
        private readonly IFileStorage _files;
        public AdminFuneralHomesController(AppDbContext db, IActivityLogger log, IFileStorage files) { _db = db; _log = log; _files = files; }

        private const int MaxPhotos = 10;
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png" };
        private int AdminId => User.GetUserId()!.Value;

        [HttpGet("")]
        public async Task<IActionResult> Index(string? q, string? status)
        {
            var query = _db.FuneralHomes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLower();
                query = query.Where(h => h.FuneralName.ToLower().Contains(term) || h.Location.ToLower().Contains(term));
            }
            if (status == "active") query = query.Where(h => h.IsActive);
            if (status == "archived") query = query.Where(h => !h.IsActive);
            ViewData["Query"] = q; ViewData["StatusFilter"] = status;
            return View(await query.OrderByDescending(h => h.IsActive).ThenBy(h => h.FuneralName).ToListAsync());
        }

        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var h = await _db.FuneralHomes.AsNoTracking().Include(x => x.Photos).FirstOrDefaultAsync(x => x.FuneralID == id);
            return h == null ? NotFound() : View(h);
        }

        // Images are stored outside wwwroot, so they are served through these authorised actions.
        [HttpGet("Logo/{id:int}")]
        public async Task<IActionResult> Logo(int id)
        {
            var stored = await _db.FuneralHomes.AsNoTracking().Where(x => x.FuneralID == id)
                .Select(x => x.LogoFileName).FirstOrDefaultAsync();
            return ServeImage(stored);
        }

        [HttpGet("Photo/{id:int}")]
        public async Task<IActionResult> Photo(int id)
        {
            var stored = await _db.FuneralHomePhotos.AsNoTracking().Where(x => x.PhotoID == id)
                .Select(x => x.StoredFileName).FirstOrDefaultAsync();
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

        [HttpGet("Create")]
        public IActionResult Create() => View("Form", new FuneralHomeFormViewModel());

        [HttpPost("Create")]
        public async Task<IActionResult> Create(FuneralHomeFormViewModel model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            var h = new FuneralHome();
            Apply(h, model);

            var saved = new List<string>();
            h.LogoFileName = await SaveLogoAsync(model, saved);
            var covers = CoverUploads(model);
            if (covers.Count > MaxPhotos)
                ModelState.AddModelError(nameof(model.CoverPhotos), $"A funeral home can have up to {MaxPhotos} cover photos.");
            else
                await AddPhotosAsync(h, covers, model, saved, 0);
            if (!ModelState.IsValid) { DiscardFiles(saved); return View("Form", model); }

            _db.FuneralHomes.Add(h);
            try { await _db.SaveChangesAsync(); }
            catch { DiscardFiles(saved); throw; }
            _log.Add(AdminId, "Funeral home added", $"Added funeral home \"{h.FuneralName}\".", "FuneralHome", h.FuneralID);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"\"{h.FuneralName}\" was added and is now visible to families.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var h = await _db.FuneralHomes.AsNoTracking().Include(x => x.Photos).FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            var vm = new FuneralHomeFormViewModel
            {
                FuneralID = h.FuneralID, FuneralName = h.FuneralName, Location = h.Location, City = h.City,
                ContactNum = h.ContactNum, EmailAddress = h.EmailAddress, Services = h.Services, Description = h.Description,
                Latitude = h.Latitude, Longitude = h.Longitude, IsActive = h.IsActive
            };
            ShowExisting(vm, h);
            return View("Form", vm);
        }

        [HttpPost("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, FuneralHomeFormViewModel model)
        {
            var h = await _db.FuneralHomes.Include(x => x.Photos).FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            model.FuneralID = id;
            ShowExisting(model, h);
            if (!ModelState.IsValid) return View("Form", model);

            var removeIds = model.RemovePhotoIds ?? new List<int>();
            var photosToRemove = h.Photos.Where(p => removeIds.Contains(p.PhotoID)).ToList();
            var covers = CoverUploads(model);
            if (h.Photos.Count - photosToRemove.Count + covers.Count > MaxPhotos)
                ModelState.AddModelError(nameof(model.CoverPhotos), $"A funeral home can have up to {MaxPhotos} cover photos. Remove some first.");

            var saved = new List<string>();
            string? oldLogo = null;
            if (ModelState.IsValid)
            {
                Apply(h, model);

                var newLogo = await SaveLogoAsync(model, saved);
                if (newLogo != null) { oldLogo = h.LogoFileName; h.LogoFileName = newLogo; }
                else if (model.RemoveLogo && h.LogoFileName != null) { oldLogo = h.LogoFileName; h.LogoFileName = null; }

                var nextOrder = h.Photos.Count == 0 ? 0 : h.Photos.Max(p => p.SortOrder) + 1;
                await AddPhotosAsync(h, covers, model, saved, nextOrder);
            }
            if (!ModelState.IsValid) { DiscardFiles(saved); _db.ChangeTracker.Clear(); return View("Form", model); }

            if (photosToRemove.Count > 0) _db.FuneralHomePhotos.RemoveRange(photosToRemove);
            _log.Add(AdminId, "Funeral home updated", $"Updated funeral home \"{h.FuneralName}\".", "FuneralHome", h.FuneralID);
            try { await _db.SaveChangesAsync(); }
            catch { DiscardFiles(saved); throw; }

            // Only remove the old files once the database change has succeeded.
            if (oldLogo != null) _files.Delete(oldLogo);
            foreach (var p in photosToRemove) _files.Delete(p.StoredFileName);
            TempData["Success"] = "Changes saved. They are now live in the Family Portal.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("SetActive/{id:int}")]
        public async Task<IActionResult> SetActive(int id, bool active)
        {
            var h = await _db.FuneralHomes.FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            h.IsActive = active;
            _log.Add(AdminId, active ? "Funeral home restored" : "Funeral home archived",
                $"{(active ? "Restored" : "Archived")} funeral home \"{h.FuneralName}\".", "FuneralHome", h.FuneralID);
            await _db.SaveChangesAsync();
            TempData["Success"] = active ? $"\"{h.FuneralName}\" is visible to families again." : $"\"{h.FuneralName}\" was archived and hidden from families.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var h = await _db.FuneralHomes.Include(x => x.Photos).FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            var filesToDelete = h.Photos.Select(p => p.StoredFileName).ToList();
            if (h.LogoFileName != null) filesToDelete.Add(h.LogoFileName);
            _db.FuneralHomes.Remove(h);
            _log.Add(AdminId, "Funeral home deleted", $"Permanently deleted funeral home \"{h.FuneralName}\".", "FuneralHome", id);
            await _db.SaveChangesAsync();
            foreach (var f in filesToDelete) _files.Delete(f);
            TempData["Success"] = $"\"{h.FuneralName}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Image upload helpers (reuse IFileStorage; images only) ----------
        private static void ShowExisting(FuneralHomeFormViewModel m, FuneralHome h)
        {
            m.HasLogo = !string.IsNullOrEmpty(h.LogoFileName);
            m.ExistingPhotos = h.Photos.OrderBy(p => p.SortOrder).ThenBy(p => p.PhotoID).ToList();
        }

        private static List<IFormFile> CoverUploads(FuneralHomeFormViewModel m) =>
            (m.CoverPhotos ?? new List<IFormFile>()).Where(f => f != null && f.Length > 0).ToList();

        private async Task<string?> SaveImageAsync(IFormFile file, string field, List<string> saved)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!ImageExtensions.Contains(ext))
            {
                ModelState.AddModelError(field, $"\"{Path.GetFileName(file.FileName)}\" is not an image. Please upload a JPG or PNG.");
                return null;
            }
            var result = await _files.SaveAsync(file);
            if (!result.Ok) { ModelState.AddModelError(field, result.Error ?? "The image could not be saved."); return null; }
            saved.Add(result.StoredName!);
            return result.StoredName;
        }

        private async Task<string?> SaveLogoAsync(FuneralHomeFormViewModel m, List<string> saved) =>
            m.LogoFile is { Length: > 0 } f ? await SaveImageAsync(f, nameof(m.LogoFile), saved) : null;

        private async Task AddPhotosAsync(FuneralHome h, List<IFormFile> covers, FuneralHomeFormViewModel m, List<string> saved, int startOrder)
        {
            var order = startOrder;
            foreach (var file in covers)
            {
                var stored = await SaveImageAsync(file, nameof(m.CoverPhotos), saved);
                if (stored == null) continue;
                var original = Path.GetFileName(file.FileName);
                h.Photos.Add(new FuneralHomePhoto
                {
                    StoredFileName = stored,
                    OriginalFileName = original.Length > 255 ? original[..255] : original,
                    ContentType = FileStorage.ContentTypeFor(stored),
                    SortOrder = order++
                });
            }
        }

        private void DiscardFiles(IEnumerable<string> storedNames)
        {
            foreach (var name in storedNames) _files.Delete(name);
        }

        private static void Apply(FuneralHome h, FuneralHomeFormViewModel m)
        {
            h.FuneralName = m.FuneralName.Trim();
            h.Location = m.Location.Trim();
            h.City = string.IsNullOrWhiteSpace(m.City) ? null : m.City.Trim();
            h.ContactNum = m.ContactNum.Trim();
            h.EmailAddress = string.IsNullOrWhiteSpace(m.EmailAddress) ? null : m.EmailAddress.Trim();
            h.Services = string.IsNullOrWhiteSpace(m.Services) ? null : string.Join("\n",
                m.Services.Split(new[] { '\n', '\r', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            h.Description = string.IsNullOrWhiteSpace(m.Description) ? null : m.Description.Trim();
            h.Latitude = m.Latitude;
            h.Longitude = m.Longitude;
            h.IsActive = m.IsActive;
        }
    }
}
