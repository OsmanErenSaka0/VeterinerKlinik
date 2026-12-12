using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class AsiTakvimiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IAsiTakvimiService asiTakvimiService) : Controller
    {
        // Admin ve Veteriner tüm hayvanların; Üye yalnızca kendi hayvanlarının aşı takvimini görür.
        public async Task<IActionResult> Index(int? evcilHayvanId, string? filtre)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var isStaff = IsAdminOrVeteriner();
            var seciliFiltre = string.IsNullOrWhiteSpace(filtre) ? "tumu" : filtre.Trim().ToLowerInvariant();

            var listeSonucu = await asiTakvimiService.GetAsiTakvimiAsync(currentUserId, isStaff, evcilHayvanId, seciliFiltre);
            if (!listeSonucu.Basarili)
            {
                if (listeSonucu.YetkisizMi)
                {
                    return Forbid();
                }

                return NotFound();
            }

            // Üst özet kartları için genel sayaçları (aktif hayvan filtresiyle) hesapla.
            var tumSonuc = seciliFiltre == "tumu"
                ? listeSonucu
                : await asiTakvimiService.GetAsiTakvimiAsync(currentUserId, isStaff, evcilHayvanId, "tumu");

            var bugun = DateTime.Today;
            var otuzGunSonra = bugun.AddDays(30);

            var viewModel = new AsiTakvimiIndexViewModel
            {
                Kayitlar = listeSonucu.Kayitlar,
                EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff, currentUserId, evcilHayvanId),
                SeciliEvcilHayvanId = evcilHayvanId,
                SeciliFiltre = seciliFiltre,
                ToplamKayitSayisi = tumSonuc.Kayitlar.Count,
                YaklasanSayisi = tumSonuc.Kayitlar.Count(a =>
                    a.SonrakiDozTarihi.HasValue &&
                    a.SonrakiDozTarihi.Value.Date >= bugun &&
                    a.SonrakiDozTarihi.Value.Date <= otuzGunSonra),
                GecikmisSayisi = tumSonuc.Kayitlar.Count(a =>
                    a.SonrakiDozTarihi.HasValue &&
                    a.SonrakiDozTarihi.Value.Date < bugun)
            };

            return View(viewModel);
        }

        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Create(int? evcilHayvanId)
        {
            var model = new AsiKaydiFormViewModel
            {
                EvcilHayvanId = evcilHayvanId,
                YapildigiTarih = DateTime.Today,
                EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff: true, string.Empty, evcilHayvanId)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Create(AsiKaydiFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff: true, string.Empty, model.EvcilHayvanId);
                return View(model);
            }

            var sonuc = await asiTakvimiService.AsiEkleAsync(new AsiKaydiIstek
            {
                EvcilHayvanId = model.EvcilHayvanId!.Value,
                AsiAdi = model.AsiAdi,
                YapildigiTarih = model.YapildigiTarih,
                SonrakiDozTarihi = model.SonrakiDozTarihi,
                Aciklama = model.Aciklama
            });

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Aşı kaydı eklenemedi.");
                model.EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff: true, string.Empty, model.EvcilHayvanId);
                return View(model);
            }

            TempData["SuccessMessage"] = "Aşı kaydı başarıyla eklendi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
        }

        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var asi = await context.AsiKayitlari
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
            {
                return NotFound();
            }

            var model = new AsiKaydiFormViewModel
            {
                Id = asi.Id,
                EvcilHayvanId = asi.EvcilHayvanId,
                AsiAdi = asi.AsiAdi,
                YapildigiTarih = asi.YapildigiTarih,
                SonrakiDozTarihi = asi.SonrakiDozTarihi,
                Aciklama = asi.Aciklama,
                EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff: true, string.Empty, asi.EvcilHayvanId)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Edit(int id, AsiKaydiFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                model.EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff: true, string.Empty, model.EvcilHayvanId);
                return View(model);
            }

            var sonuc = await asiTakvimiService.AsiGuncelleAsync(id, new AsiKaydiIstek
            {
                EvcilHayvanId = model.EvcilHayvanId!.Value,
                AsiAdi = model.AsiAdi,
                YapildigiTarih = model.YapildigiTarih,
                SonrakiDozTarihi = model.SonrakiDozTarihi,
                Aciklama = model.Aciklama
            });

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Aşı kaydı güncellenemedi.");
                model.EvcilHayvanlar = await GetEvcilHayvanSecenekleriAsync(isStaff: true, string.Empty, model.EvcilHayvanId);
                return View(model);
            }

            TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
        }

        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var asi = await context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan!)
                    .ThenInclude(e => e.Sahip)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
            {
                return NotFound();
            }

            return View(asi);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var asi = await context.AsiKayitlari
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            var sonuc = await asiTakvimiService.AsiSilAsync(id);
            if (!sonuc.Basarili)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index), new { evcilHayvanId = asi?.EvcilHayvanId });
        }

        private bool IsAdminOrVeteriner() =>
            User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

        private async Task<List<SelectListItem>> GetEvcilHayvanSecenekleriAsync(
            bool isStaff,
            string currentUserId,
            int? selectedId = null)
        {
            var query = context.EvcilHayvanlar
                .AsNoTracking()
                .Include(e => e.Sahip)
                .AsQueryable();

            if (!isStaff)
            {
                query = query.Where(e => e.SahipId == currentUserId);
            }

            return await query
                .OrderBy(e => e.Ad)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = isStaff && e.Sahip != null
                        ? $"{e.Ad} ({e.Tur}) - {e.Sahip.Ad} {e.Sahip.Soyad}"
                        : $"{e.Ad} ({e.Tur})",
                    Selected = selectedId == e.Id
                })
                .ToListAsync();
        }
    }
}
