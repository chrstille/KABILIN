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
        /// <summary>Most pictures one funeral home can have, and most that can be sent at once.</summary>
        private const int MaxImagesPerHome = 12;
        private const int MaxImagesPerUpload = 8;
        private const int MaxRequestBytes = 60 * 1024 * 1024;

        private readonly AppDbContext _db;
        private readonly IActivityLogger _log;
        private readonly IFileStorage _files;
        public AdminFuneralHomesController(AppDbContext db, IActivityLogger log, IFileStorage files)
        { _db = db; _log = log; _files = files; }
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
            var h = await _db.FuneralHomes.AsNoTracking().Include(x => x.Images).FirstOrDefaultAsync(x => x.FuneralID == id);
            return h == null ? NotFound() : View(h);
        }

        [HttpGet("Create")]
        public IActionResult Create() => View("Form", new FuneralHomeFormViewModel());

        [HttpPost("Create")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> Create(FuneralHomeFormViewModel model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            var h = new FuneralHome();
            Apply(h, model);
            _db.FuneralHomes.Add(h);
            await _db.SaveChangesAsync();
            _log.Add(AdminId, "Funeral home added", $"Added funeral home \"{h.FuneralName}\".", "FuneralHome", h.FuneralID);
            var (added, errors) = await AddImagesAsync(h.FuneralID, model.Photos);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"\"{h.FuneralName}\" was added and is now visible to families." + (added > 0 ? $" {added} picture(s) uploaded." : "");
            if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var h = await _db.FuneralHomes.AsNoTracking().FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            return View("Form", new FuneralHomeFormViewModel
            {
                FuneralID = h.FuneralID, FuneralName = h.FuneralName, Location = h.Location, City = h.City,
                ContactNum = h.ContactNum, EmailAddress = h.EmailAddress, Services = h.Services, Description = h.Description,
                Latitude = h.Latitude, Longitude = h.Longitude, IsActive = h.IsActive
            });
        }

        [HttpPost("Edit/{id:int}")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> Edit(int id, FuneralHomeFormViewModel model)
        {
            model.FuneralID = id;
            if (!ModelState.IsValid) return View("Form", model);
            var h = await _db.FuneralHomes.FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            Apply(h, model);
            _log.Add(AdminId, "Funeral home updated", $"Updated funeral home \"{h.FuneralName}\".", "FuneralHome", h.FuneralID);
            var (added, errors) = await AddImagesAsync(h.FuneralID, model.Photos);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Changes saved. They are now live in the Family Portal." + (added > 0 ? $" {added} picture(s) uploaded." : "");
            if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
            return RedirectToAction(nameof(Index));
        }

        // ---------- Pictures ----------

        [HttpPost("UploadImages/{id:int}")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> UploadImages(int id, List<IFormFile>? photos)
        {
            var h = await _db.FuneralHomes.AsNoTracking().FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            if (photos == null || photos.Count == 0 || photos.All(f => f.Length == 0))
            {
                TempData["Error"] = "Choose at least one picture to upload.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var (added, errors) = await AddImagesAsync(id, photos);
            if (added > 0)
            {
                _log.Add(AdminId, "Funeral home pictures added", $"Added {added} picture(s) to \"{h.FuneralName}\".", "FuneralHome", id);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"{added} picture(s) uploaded.";
            }
            if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost("MakeFeatured/{imageId:int}")]
        public async Task<IActionResult> MakeFeatured(int imageId)
        {
            var img = await _db.FuneralHomeImages.FirstOrDefaultAsync(i => i.ImageID == imageId);
            if (img == null) return NotFound();
            var first = await _db.FuneralHomeImages.Where(i => i.FuneralID == img.FuneralID).MinAsync(i => i.SortOrder);
            img.SortOrder = first - 1;
            await _db.SaveChangesAsync();
            TempData["Success"] = "That picture is now the featured picture.";
            return RedirectToAction(nameof(Details), new { id = img.FuneralID });
        }

        [HttpPost("DeleteImage/{imageId:int}")]
        public async Task<IActionResult> DeleteImage(int imageId)
        {
            var img = await _db.FuneralHomeImages.Include(i => i.FuneralHome).FirstOrDefaultAsync(i => i.ImageID == imageId);
            if (img == null) return NotFound();
            var funeralId = img.FuneralID;
            var stored = img.StoredFileName;
            _db.FuneralHomeImages.Remove(img);
            _log.Add(AdminId, "Funeral home picture removed", $"Removed a picture from \"{img.FuneralHome?.FuneralName}\".", "FuneralHome", funeralId);
            await _db.SaveChangesAsync();
            _files.Delete(stored);
            TempData["Success"] = "The picture was removed.";
            return RedirectToAction(nameof(Details), new { id = funeralId });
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
            var h = await _db.FuneralHomes.Include(x => x.Images).FirstOrDefaultAsync(x => x.FuneralID == id);
            if (h == null) return NotFound();
            var storedNames = h.Images.Select(i => i.StoredFileName).ToList();
            _db.FuneralHomes.Remove(h); // picture rows are removed by the cascade
            _log.Add(AdminId, "Funeral home deleted", $"Permanently deleted funeral home \"{h.FuneralName}\".", "FuneralHome", id);
            await _db.SaveChangesAsync();
            foreach (var name in storedNames) _files.Delete(name);
            TempData["Success"] = $"\"{h.FuneralName}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Validates and stores the pictures, and queues their rows (the caller saves).
        /// Invalid files are skipped and reported; valid ones are still kept.
        /// </summary>
        private async Task<(int Added, List<string> Errors)> AddImagesAsync(int funeralId, List<IFormFile>? photos)
        {
            var errors = new List<string>();
            var files = (photos ?? new()).Where(f => f.Length > 0).ToList();
            if (files.Count == 0) return (0, errors);

            if (files.Count > MaxImagesPerUpload)
            {
                errors.Add($"Only the first {MaxImagesPerUpload} pictures were uploaded; add the rest in a second batch.");
                files = files.Take(MaxImagesPerUpload).ToList();
            }

            var existing = await _db.FuneralHomeImages.Where(i => i.FuneralID == funeralId).Select(i => i.SortOrder).ToListAsync();
            var room = MaxImagesPerHome - existing.Count;
            if (room <= 0)
            {
                errors.Add($"A funeral home can have up to {MaxImagesPerHome} pictures. Remove one before adding another.");
                return (0, errors);
            }
            if (files.Count > room)
            {
                errors.Add($"Only {room} more picture(s) fit (limit is {MaxImagesPerHome}).");
                files = files.Take(room).ToList();
            }

            var order = existing.Count == 0 ? 0 : existing.Max() + 1;
            var added = 0;
            foreach (var file in files)
            {
                var result = await _files.SaveImageAsync(file);
                if (!result.Ok) { errors.Add(result.Error!); continue; }

                _db.FuneralHomeImages.Add(new FuneralHomeImage
                {
                    FuneralID = funeralId,
                    StoredFileName = result.StoredName!,
                    OriginalFileName = Path.GetFileName(file.FileName) is { Length: > 255 } n ? n[..255] : Path.GetFileName(file.FileName),
                    ContentType = FileStorage.ContentTypeFor(result.StoredName!),
                    SortOrder = order++
                });
                added++;
            }
            return (added, errors);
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
