using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanlarController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment webHostEnvironment) : Controller
    {
        private const string UploadRelativeFolder = "/uploads/evcil-hayvanlar/";
        private const long MaxPhotoBytes = 5 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".jfif", ".png", ".webp", ".gif"];
        private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/pjpeg", "image/jfif", "image/png", "image/webp", "image/gif"];

        // Üye yalnızca kendi hayvanlarını; Admin ve Veteriner tüm kayıtları (arama filtresiyle) görebilir.
        public async Task<IActionResult> Index(string? arama, string? tur)
        {
            var isStaff = IsAdminOrVeteriner();
            var currentUserId = userManager.GetUserId(User);

            var query = context.EvcilHayvanlar
                .AsNoTracking()
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (!isStaff)
            {
                query = query.Where(e => e.SahipId == currentUserId);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var term = arama.Trim();
                query = query.Where(e =>
                    e.Ad.Contains(term) ||
                    (e.Irk != null && e.Irk.Contains(term)) ||
                    (isStaff && e.Sahip != null && (e.Sahip.Ad.Contains(term) || e.Sahip.Soyad.Contains(term))));
            }

            if (!string.IsNullOrWhiteSpace(tur))
            {
                var selectedTur = tur.Trim();
                query = query.Where(e => e.Tur == selectedTur);
            }

            ViewBag.Arama = arama;
            ViewBag.SeciliTur = tur;
            ViewBag.Turler = await context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => isStaff || e.SahipId == currentUserId)
                .Select(e => e.Tur)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();

            var hayvanlar = await query
                .OrderBy(e => e.Ad)
                .ToListAsync();

            return View(hayvanlar);
        }

        // IDOR koruması: Üye URL'den ID değiştirerek başka bir üyenin hayvanını görüntüleyemez.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hayvan = await context.EvcilHayvanlar
                .AsNoTracking()
                .AsSplitQuery()
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(e => e.Randevular.OrderByDescending(r => r.BaslangicTarihiSaati))
                    .ThenInclude(r => r.Hizmet)
                .Include(e => e.Randevular)
                    .ThenInclude(r => r.Veteriner!)
                        .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            if (!CanViewPet(hayvan))
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Uye}")]
        public async Task<IActionResult> Create(string? sahipId)
        {
            var model = new EvcilHayvanFormViewModel();
            if (User.IsInRole(AppRoles.Admin))
            {
                model.SahipId = sahipId;
                model.Uyeler = await GetUyeSecenekleriAsync(sahipId);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Uye}")]
        public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
        {
            var isAdmin = User.IsInRole(AppRoles.Admin);
            var currentUserId = userManager.GetUserId(User);

            // Üye rolünde SahipId her zaman oturumdaki kullanıcıdan alınır (IDOR / Mass Assignment koruması).
            var targetSahipId = isAdmin ? model.SahipId : currentUserId;
            if (string.IsNullOrWhiteSpace(targetSahipId))
            {
                ModelState.AddModelError(nameof(model.SahipId), "Hayvan sahibi seçilmelidir.");
            }
            else if (isAdmin && !await context.Users.AnyAsync(u => u.Id == targetSahipId))
            {
                ModelState.AddModelError(nameof(model.SahipId), "Seçilen kullanıcı bulunamadı.");
            }

            ValidateCommonFields(model);

            if (!ModelState.IsValid)
            {
                if (isAdmin)
                {
                    model.Uyeler = await GetUyeSecenekleriAsync(model.SahipId);
                }

                return View(model);
            }

            string? savedPhotoPath = null;
            if (model.Fotograf != null && model.Fotograf.Length > 0)
            {
                try
                {
                    savedPhotoPath = await SaveFotografAsync(model.Fotograf);
                }
                catch (IOException)
                {
                    ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf diske kaydedilirken geçici bir sorun oluştu. Lütfen tekrar deneyiniz.");
                    if (isAdmin)
                    {
                        model.Uyeler = await GetUyeSecenekleriAsync(model.SahipId);
                    }

                    return View(model);
                }
            }

            var hayvan = new EvcilHayvan
            {
                SahipId = targetSahipId!,
                Ad = model.Ad.Trim(),
                Tur = model.Tur.Trim(),
                Irk = model.Irk?.Trim(),
                DogumTarihi = model.DogumTarihi,
                Kilo = model.Kilo,
                FotografYolu = savedPhotoPath
            };

            context.EvcilHayvanlar.Add(hayvan);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Evcil hayvan kaydı başarıyla oluşturuldu.";
            return isAdmin
                ? RedirectToAction("Index", "Uyeler")
                : RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Uye}")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hayvan = await context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            if (!CanModifyPet(hayvan))
            {
                return Forbid();
            }

            var model = new EvcilHayvanFormViewModel
            {
                Id = hayvan.Id,
                SahipId = hayvan.SahipId,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotografYolu = hayvan.FotografYolu
            };

            if (User.IsInRole(AppRoles.Admin))
            {
                model.Uyeler = await GetUyeSecenekleriAsync(hayvan.SahipId);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Uye}")]
        public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var hayvan = await context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }

            // IDOR koruması: Üye başkasının hayvanını güncelleyemez.
            if (!CanModifyPet(hayvan))
            {
                return Forbid();
            }

            var isAdmin = User.IsInRole(AppRoles.Admin);
            if (isAdmin)
            {
                if (string.IsNullOrWhiteSpace(model.SahipId) || !await context.Users.AnyAsync(u => u.Id == model.SahipId))
                {
                    ModelState.AddModelError(nameof(model.SahipId), "Geçerli bir hayvan sahibi seçiniz.");
                }
            }

            ValidateCommonFields(model);

            if (!ModelState.IsValid)
            {
                model.MevcutFotografYolu = hayvan.FotografYolu;
                if (isAdmin)
                {
                    model.Uyeler = await GetUyeSecenekleriAsync(model.SahipId ?? hayvan.SahipId);
                }

                return View(model);
            }

            if (isAdmin && !string.IsNullOrWhiteSpace(model.SahipId))
            {
                hayvan.SahipId = model.SahipId;
            }

            hayvan.Ad = model.Ad.Trim();
            hayvan.Tur = model.Tur.Trim();
            hayvan.Irk = model.Irk?.Trim();
            hayvan.DogumTarihi = model.DogumTarihi;
            hayvan.Kilo = model.Kilo;

            // Yeni fotoğraf yüklendiyse yenisini kaydet ve eski dosyayı güvenli şekilde temizle.
            if (model.Fotograf != null && model.Fotograf.Length > 0)
            {
                var eskiYol = hayvan.FotografYolu;
                try
                {
                    hayvan.FotografYolu = await SaveFotografAsync(model.Fotograf);
                }
                catch (IOException)
                {
                    ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf diske kaydedilirken geçici bir sorun oluştu. Lütfen tekrar deneyiniz.");
                    model.MevcutFotografYolu = hayvan.FotografYolu;
                    if (isAdmin)
                    {
                        model.Uyeler = await GetUyeSecenekleriAsync(model.SahipId ?? hayvan.SahipId);
                    }

                    return View(model);
                }

                DeleteFotografIfLocal(eskiYol);
            }
            else if (model.FotografSil && !string.IsNullOrWhiteSpace(hayvan.FotografYolu))
            {
                DeleteFotografIfLocal(hayvan.FotografYolu);
                hayvan.FotografYolu = null;
            }

            await context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Uye}")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hayvan = await context.EvcilHayvanlar
                .AsNoTracking()
                .AsSplitQuery()
                .Include(e => e.Sahip)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            if (!CanModifyPet(hayvan))
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Uye}")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }

            // IDOR koruması: Üye yalnızca kendi hayvanını silebilir.
            if (!CanModifyPet(hayvan))
            {
                return Forbid();
            }

            var hasAppointments = await context.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
            if (hasAppointments)
            {
                TempData["ErrorMessage"] = "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var eskiFoto = hayvan.FotografYolu;
            context.EvcilHayvanlar.Remove(hayvan);
            await context.SaveChangesAsync();
            DeleteFotografIfLocal(eskiFoto);

            TempData["SuccessMessage"] = "Evcil hayvan kaydı silindi.";
            return User.IsInRole(AppRoles.Admin)
                ? RedirectToAction("Index", "Uyeler")
                : RedirectToAction(nameof(Index));
        }

        private bool IsAdminOrVeteriner() =>
            User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

        private bool CanViewPet(EvcilHayvan hayvan)
        {
            if (IsAdminOrVeteriner())
            {
                return true;
            }

            var currentUserId = userManager.GetUserId(User);
            return !string.IsNullOrEmpty(currentUserId) && hayvan.SahipId == currentUserId;
        }

        private bool CanModifyPet(EvcilHayvan hayvan)
        {
            if (User.IsInRole(AppRoles.Admin))
            {
                return true;
            }

            var currentUserId = userManager.GetUserId(User);
            return User.IsInRole(AppRoles.Uye) && !string.IsNullOrEmpty(currentUserId) && hayvan.SahipId == currentUserId;
        }

        private void ValidateCommonFields(EvcilHayvanFormViewModel model)
        {
            if (model.DogumTarihi.HasValue && model.DogumTarihi.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");
            }

            if (model.Fotograf == null || model.Fotograf.Length == 0)
            {
                return;
            }

            if (model.Fotograf.Length > MaxPhotoBytes)
            {
                ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf boyutu en fazla 5 MB olabilir.");
            }

            var ext = Path.GetExtension(model.Fotograf.FileName ?? string.Empty).ToLowerInvariant();
            var contentType = (model.Fotograf.ContentType ?? string.Empty).ToLowerInvariant();
            var contentTypeGecerli = string.IsNullOrWhiteSpace(contentType) ||
                                     contentType == "application/octet-stream" ||
                                     AllowedContentTypes.Contains(contentType);

            if (!AllowedExtensions.Contains(ext) || !contentTypeGecerli)
            {
                ModelState.AddModelError(nameof(model.Fotograf), "Yalnızca JPG, PNG, WEBP veya GIF formatında fotoğraf yükleyebilirsiniz.");
            }
        }

        private async Task<string> SaveFotografAsync(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (ext == ".jfif")
            {
                ext = ".jpg";
            }

            var webRoot = string.IsNullOrWhiteSpace(webHostEnvironment.WebRootPath)
                ? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot")
                : webHostEnvironment.WebRootPath;

            var uploadDir = Path.Combine(webRoot, "uploads", "evcil-hayvanlar");
            Directory.CreateDirectory(uploadDir);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadDir, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            await file.CopyToAsync(stream);

            return $"{UploadRelativeFolder}{fileName}";
        }

        private void DeleteFotografIfLocal(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith(UploadRelativeFolder, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                var webRoot = string.IsNullOrWhiteSpace(webHostEnvironment.WebRootPath)
                    ? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot")
                    : webHostEnvironment.WebRootPath;

                var fileName = Path.GetFileName(relativePath);
                var fullPath = Path.Combine(webRoot, "uploads", "evcil-hayvanlar", fileName);
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch (IOException)
            {
                // Eski dosya geçici olarak OneDrive veya başka bir işlem tarafından kilitliyse güncelleme akışını kesme.
            }
            catch (UnauthorizedAccessException)
            {
                // Dosya silme izni geçici olarak engellendiyse yeni fotoğraf kaydını koru.
            }
        }

        private async Task<List<SelectListItem>> GetUyeSecenekleriAsync(string? selectedId = null)
        {
            var uyeler = await userManager.GetUsersInRoleAsync(AppRoles.Uye);
            return uyeler
                .OrderBy(u => u.Ad)
                .ThenBy(u => u.Soyad)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.AdSoyad} ({u.Email})",
                    Selected = u.Id == selectedId
                })
                .ToList();
        }
    }
}
