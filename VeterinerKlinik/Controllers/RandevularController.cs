using System.Globalization;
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
    public class RandevularController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IRandevuService randevuService) : Controller
    {
        // Admin tüm randevuları, Veteriner kendi randevularını, Üye kendi hayvanlarının randevularını görür.
        public async Task<IActionResult> Index(RandevuDurumu? durum)
        {
            var currentUserId = userManager.GetUserId(User);
            var isAdmin = User.IsInRole(AppRoles.Admin);
            var isVeteriner = User.IsInRole(AppRoles.Veteriner);

            var query = context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan!)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Veteriner!)
                    .ThenInclude(v => v.User)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!isAdmin)
            {
                if (isVeteriner)
                {
                    query = query.Where(r => r.Veteriner != null && r.Veteriner.UserId == currentUserId);
                }
                else
                {
                    query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == currentUserId);
                }
            }

            if (durum.HasValue)
            {
                query = query.Where(r => r.Durum == durum.Value);
            }

            ViewBag.SeciliDurum = durum;

            var randevular = await query
                .OrderByDescending(r => r.BaslangicTarihiSaati)
                .ToListAsync();

            return View(randevular);
        }

        // IDOR koruması: Yalnızca Admin, atanan Veteriner veya hayvanın sahibi randevu detayını görebilir.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var randevu = await context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan!)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Veteriner!)
                    .ThenInclude(v => v.User)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!CanViewRandevu(randevu))
            {
                return Forbid();
            }

            return View(randevu);
        }

        [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
        public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId, int? veterinerId)
        {
            var varsayilanTarih = DateTime.Today.AddDays(1);
            while (varsayilanTarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                varsayilanTarih = varsayilanTarih.AddDays(1);
            }

            var model = new RandevuCreateViewModel
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                Tarih = varsayilanTarih
            };

            await PopulateCreateListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
        public async Task<IActionResult> Create(RandevuCreateViewModel model)
        {
            if (!TimeSpan.TryParseExact(model.Saat, @"hh\:mm", CultureInfo.InvariantCulture, out var seciliSaat))
            {
                ModelState.AddModelError(nameof(model.Saat), "Geçerli bir randevu saati seçiniz.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateCreateListsAsync(model);
                return View(model);
            }

            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var isAdmin = User.IsInRole(AppRoles.Admin);

            var istek = new RandevuOlusturIstek
            {
                EvcilHayvanId = model.EvcilHayvanId!.Value,
                HizmetId = model.HizmetId!.Value,
                VeterinerId = model.VeterinerId!.Value,
                BaslangicTarihiSaati = model.Tarih.Date.Add(seciliSaat),
                SikayetNotu = model.SikayetNotu
            };

            var sonuc = await randevuService.RandevuOlusturAsync(istek, currentUserId, isAdmin);
            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu oluşturulamadı.");
                await PopulateCreateListsAsync(model);
                return View(model);
            }

            TempData["SuccessMessage"] = "Randevu talebiniz başarıyla oluşturuldu. Hekim onayı bekleniyor.";
            return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
        }

        // Seçilen hizmeti verebilen aktif veterinerleri JSON olarak döndürür.
        [HttpGet]
        [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
        public async Task<IActionResult> HizmeteGoreVeterinerler(int hizmetId)
        {
            var veterinerler = await context.VeterinerHizmetler
                .AsNoTracking()
                .Where(vh => vh.HizmetId == hizmetId && vh.Veteriner != null && vh.Veteriner.AktifMi)
                .OrderBy(vh => vh.Veteriner!.User!.Ad)
                .ThenBy(vh => vh.Veteriner!.User!.Soyad)
                .Select(vh => new
                {
                    id = vh.VeterinerId,
                    adSoyad = $"Dr. {vh.Veteriner!.User!.Ad} {vh.Veteriner.User.Soyad} ({vh.Veteriner.UzmanlikAlani})"
                })
                .ToListAsync();

            return Json(veterinerler);
        }

        // Seçilen veteriner, hizmet ve tarih için çakışmasız uygun saatleri JSON olarak döndürür.
        [HttpGet]
        [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
        public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateTime tarih)
        {
            var saatler = await randevuService.GetUygunSaatlerAsync(veterinerId, hizmetId, tarih);
            return Json(saatler.Select(s => s.ToString(@"hh\:mm")));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Onayla(int id, string? returnUrl = null)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var sonuc = await randevuService.DurumGuncelleAsync(id, RandevuDurumu.Onaylandi, currentUserId, User.IsInRole(AppRoles.Admin));

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = sonuc.HataMesaji;
            }
            else
            {
                TempData["SuccessMessage"] = "Randevu onaylandı.";
            }

            return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Reddet(int id, string? returnUrl = null)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var sonuc = await randevuService.DurumGuncelleAsync(id, RandevuDurumu.Reddedildi, currentUserId, User.IsInRole(AppRoles.Admin));

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = sonuc.HataMesaji;
            }
            else
            {
                TempData["SuccessMessage"] = "Randevu reddedildi.";
            }

            return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Index));
        }

        // Onaylı randevuyu muayene notu kaydederek tamamlandı durumuna geçirir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Tamamla(int id, string muayeneNotu)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var sonuc = await randevuService.DurumGuncelleAsync(
                id,
                RandevuDurumu.Tamamlandi,
                currentUserId,
                User.IsInRole(AppRoles.Admin),
                muayeneNotu);

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = sonuc.HataMesaji;
            }
            else
            {
                TempData["SuccessMessage"] = "Randevu tamamlandı ve muayene notu kaydedildi.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // Tamamlanmış randevunun muayene notunu günceller.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> MuayeneNotuGuncelle(int id, string muayeneNotu)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var sonuc = await randevuService.MuayeneNotuGuncelleAsync(
                id,
                muayeneNotu,
                currentUserId,
                User.IsInRole(AppRoles.Admin));

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = sonuc.HataMesaji;
            }
            else
            {
                TempData["SuccessMessage"] = "Muayene notu başarıyla güncellendi.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
        public async Task<IActionResult> IptalEt(int id)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var sonuc = await randevuService.IptalEtAsync(id, currentUserId, User.IsInRole(AppRoles.Admin));

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] = sonuc.HataMesaji;
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["SuccessMessage"] = "Randevu talebiniz iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        private bool CanViewRandevu(Randevu randevu)
        {
            if (User.IsInRole(AppRoles.Admin))
            {
                return true;
            }

            var currentUserId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return false;
            }

            if (User.IsInRole(AppRoles.Veteriner))
            {
                return randevu.Veteriner?.UserId == currentUserId;
            }

            return randevu.EvcilHayvan?.SahipId == currentUserId;
        }

        private async Task PopulateCreateListsAsync(RandevuCreateViewModel model)
        {
            var isAdmin = User.IsInRole(AppRoles.Admin);
            var currentUserId = userManager.GetUserId(User);

            var petQuery = context.EvcilHayvanlar
                .AsNoTracking()
                .Include(e => e.Sahip)
                .AsQueryable();

            if (!isAdmin)
            {
                petQuery = petQuery.Where(e => e.SahipId == currentUserId);
            }

            model.EvcilHayvanlar = await petQuery
                .OrderBy(e => e.Ad)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = isAdmin && e.Sahip != null
                        ? $"{e.Ad} ({e.Tur}) - {e.Sahip.Ad} {e.Sahip.Soyad}"
                        : $"{e.Ad} ({e.Tur})",
                    Selected = model.EvcilHayvanId == e.Id
                })
                .ToListAsync();

            model.Hizmetler = await context.Hizmetler
                .AsNoTracking()
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ad)
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.Ad} ({h.SureDakika} dk · {h.Ucret:N2} TL)",
                    Selected = model.HizmetId == h.Id
                })
                .ToListAsync();

            var vetQuery = context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Where(v => v.AktifMi);

            if (model.HizmetId.HasValue)
            {
                vetQuery = vetQuery.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == model.HizmetId.Value));
            }

            model.Veterinerler = await vetQuery
                .OrderBy(v => v.User!.Ad)
                .ThenBy(v => v.User!.Soyad)
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"Dr. {v.User!.Ad} {v.User.Soyad} ({v.UzmanlikAlani})",
                    Selected = model.VeterinerId == v.Id
                })
                .ToListAsync();

            if (model.VeterinerId.HasValue && model.HizmetId.HasValue)
            {
                var saatler = await randevuService.GetUygunSaatlerAsync(
                    model.VeterinerId.Value,
                    model.HizmetId.Value,
                    model.Tarih);
                model.UygunSaatler = saatler.Select(s => s.ToString(@"hh\:mm")).ToList();
            }
        }
    }
}
