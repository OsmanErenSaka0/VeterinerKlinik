using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class VeterinerlerController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager) : Controller
    {
        // Tüm ziyaretçiler aktif hekimleri, Admin ise pasif kayıtları da görebilir.
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var isAdmin = User.IsInRole(AppRoles.Admin);
            var query = context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .AsQueryable();

            if (!isAdmin)
            {
                query = query.Where(v => v.AktifMi);
            }

            var veterinerler = await query
                .OrderBy(v => v.User!.Ad)
                .ThenBy(v => v.User!.Soyad)
                .ToListAsync();

            return View(veterinerler);
        }

        // Seçilen hekimin uzmanlık, hizmetler ve haftalık çalışma saatlerini gösterir.
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null || (!veteriner.AktifMi && !User.IsInRole(AppRoles.Admin)))
            {
                return NotFound();
            }

            return View(veteriner);
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create()
        {
            var model = new VeterinerCreateViewModel
            {
                TumHizmetler = await GetHizmetSecenekleriAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create(VeterinerCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await GetHizmetSecenekleriAsync();
                return View(model);
            }

            var email = model.Email.Trim();
            var existingUser = await userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var.");
                model.TumHizmetler = await GetHizmetSecenekleriAsync();
                return View(model);
            }

            // Yeni hekim için Identity kullanıcı hesabı oluştur ve Veteriner rolüne ata.
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim(),
                PhoneNumber = model.PhoneNumber?.Trim(),
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                model.TumHizmetler = await GetHizmetSecenekleriAsync();
                return View(model);
            }

            await userManager.AddToRoleAsync(user, AppRoles.Veteriner);

            var veteriner = new Veteriner
            {
                UserId = user.Id,
                UzmanlikAlani = model.UzmanlikAlani.Trim(),
                Biyografi = model.Biyografi?.Trim(),
                AktifMi = model.AktifMi
            };

            context.Veterinerler.Add(veteriner);
            await context.SaveChangesAsync();

            // Seçilen hizmetleri ve varsayılan hafta içi çalışma saatlerini kaydet.
            var gecerliHizmetIdler = await FilterValidHizmetIdsAsync(model.SeciliHizmetIdler);
            foreach (var hizmetId in gecerliHizmetIdler)
            {
                context.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veteriner.Id,
                    HizmetId = hizmetId
                });
            }

            var klinik = await context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
            var acilis = klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0);
            var kapanis = klinik?.KapanisSaati ?? new TimeSpan(18, 0, 0);

            foreach (var gun in GunHelper.HaftaSirasi.Take(5))
            {
                context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = veteriner.Id,
                    Gun = gun,
                    BaslangicSaati = acilis,
                    BitisSaati = kapanis,
                    MusaitMi = true
                });
            }

            await context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Veteriner hekim başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null || veteriner.User == null)
            {
                return NotFound();
            }

            var model = new VeterinerEditViewModel
            {
                Id = veteriner.Id,
                Email = veteriner.User.Email ?? string.Empty,
                Ad = veteriner.User.Ad,
                Soyad = veteriner.User.Soyad,
                PhoneNumber = veteriner.User.PhoneNumber,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                Biyografi = veteriner.Biyografi,
                AktifMi = veteriner.AktifMi,
                SeciliHizmetIdler = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList(),
                TumHizmetler = await GetHizmetSecenekleriAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int id, VeterinerEditViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await GetHizmetSecenekleriAsync();
                return View(model);
            }

            var veteriner = await context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null || veteriner.User == null)
            {
                return NotFound();
            }

            // E-posta değiştiyse başka kullanıcıyla çakışma kontrolü yap ve Identity üzerinden güncelle.
            var yeniEmail = model.Email.Trim();
            if (!string.Equals(veteriner.User.Email, yeniEmail, StringComparison.OrdinalIgnoreCase))
            {
                var existingUser = await userManager.FindByEmailAsync(yeniEmail);
                if (existingUser != null && existingUser.Id != veteriner.UserId)
                {
                    ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor.");
                    model.TumHizmetler = await GetHizmetSecenekleriAsync();
                    return View(model);
                }

                var emailResult = await userManager.SetEmailAsync(veteriner.User, yeniEmail);
                if (!emailResult.Succeeded)
                {
                    foreach (var error in emailResult.Errors)
                    {
                        ModelState.AddModelError(nameof(model.Email), error.Description);
                    }

                    model.TumHizmetler = await GetHizmetSecenekleriAsync();
                    return View(model);
                }

                var userNameResult = await userManager.SetUserNameAsync(veteriner.User, yeniEmail);
                if (!userNameResult.Succeeded)
                {
                    foreach (var error in userNameResult.Errors)
                    {
                        ModelState.AddModelError(nameof(model.Email), error.Description);
                    }

                    model.TumHizmetler = await GetHizmetSecenekleriAsync();
                    return View(model);
                }

                veteriner.User.EmailConfirmed = true;
            }

            veteriner.User.Ad = model.Ad.Trim();
            veteriner.User.Soyad = model.Soyad.Trim();
            veteriner.User.PhoneNumber = model.PhoneNumber?.Trim();

            veteriner.UzmanlikAlani = model.UzmanlikAlani.Trim();
            veteriner.Biyografi = model.Biyografi?.Trim();
            veteriner.AktifMi = model.AktifMi;

            // Hekimin verebildiği hizmet listesini güncelle.
            context.VeterinerHizmetler.RemoveRange(veteriner.VeterinerHizmetler);
            var gecerliHizmetIdler = await FilterValidHizmetIdsAsync(model.SeciliHizmetIdler);
            foreach (var hizmetId in gecerliHizmetIdler)
            {
                context.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veteriner.Id,
                    HizmetId = hizmetId
                });
            }

            await context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Veteriner hekim bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // Veteriner hekimi tamamen silmek yerine pasife alma veya tekrar aktifleştirme onay ekranını gösterir.
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DurumDegistir(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            ViewBag.ToplamRandevuSayisi = await context.Randevular.CountAsync(r => r.VeterinerId == veteriner.Id);
            ViewBag.AktifRandevuSayisi = await context.Randevular.CountAsync(r =>
                r.VeterinerId == veteriner.Id &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));

            return View(veteriner);
        }

        // Veteriner hekim kaydını geçmiş randevuları koruyarak pasife alır veya yeniden aktifleştirir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DurumDegistirOnay(int id)
        {
            var veteriner = await context.Veterinerler
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            veteriner.AktifMi = !veteriner.AktifMi;
            await context.SaveChangesAsync();

            var adSoyad = veteriner.User?.AdSoyad ?? "Veteriner hekim";
            TempData["SuccessMessage"] = veteriner.AktifMi
                ? $"Dr. {adSoyad} tekrar aktif duruma alındı ve randevu seçimlerinde görünür hale geldi."
                : $"Dr. {adSoyad} pasif duruma alındı. Geçmiş randevu kayıtları korundu ve yeni randevu seçimlerinden gizlendi.";

            return RedirectToAction(nameof(Index));
        }

        // Giriş yapan veteriner hekimi doğrudan kendi çalışma saatleri ekranına yönlendirir.
        [Authorize(Roles = AppRoles.Veteriner)]
        public async Task<IActionResult> CalismaSaatlerim()
        {
            var currentUserId = userManager.GetUserId(User);
            var veteriner = await context.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.UserId == currentUserId);

            if (veteriner == null)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Musaitlik), new { id = veteriner.Id });
        }

        // Admin tüm hekimlerin, Veteriner ise yalnızca kendi çalışma saatlerini düzenleyebilir.
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Musaitlik(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            if (!CanManageMusaitlik(veteriner))
            {
                return Forbid();
            }

            var klinik = await context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
            var acilis = klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0);
            var kapanis = klinik?.KapanisSaati ?? new TimeSpan(18, 0, 0);
            var mevcutMap = veteriner.Musaitlikler.ToDictionary(m => m.Gun);

            var model = new VeterinerMusaitlikViewModel
            {
                VeterinerId = veteriner.Id,
                VeterinerAdSoyad = veteriner.User?.AdSoyad ?? "Veteriner Hekim",
                KlinikAcilisSaati = acilis,
                KlinikKapanisSaati = kapanis,
                Gunler = GunHelper.HaftaSirasi.Select(gun =>
                {
                    if (mevcutMap.TryGetValue(gun, out var mevcut))
                    {
                        return new GunMusaitlikItem
                        {
                            Gun = gun,
                            GunAdi = GunHelper.TurkceAd(gun),
                            MusaitMi = mevcut.MusaitMi,
                            BaslangicSaati = mevcut.BaslangicSaati,
                            BitisSaati = mevcut.BitisSaati
                        };
                    }

                    return new GunMusaitlikItem
                    {
                        Gun = gun,
                        GunAdi = GunHelper.TurkceAd(gun),
                        MusaitMi = false,
                        BaslangicSaati = acilis,
                        BitisSaati = kapanis
                    };
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
        public async Task<IActionResult> Musaitlik(VeterinerMusaitlikViewModel model)
        {
            var veteriner = await context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);

            if (veteriner == null)
            {
                return NotFound();
            }

            // IDOR koruması: Veteriner yalnızca kendi çalışma saatlerini güncelleyebilir.
            if (!CanManageMusaitlik(veteriner))
            {
                return Forbid();
            }

            var klinik = await context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
            var acilis = klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0);
            var kapanis = klinik?.KapanisSaati ?? new TimeSpan(18, 0, 0);

            model.VeterinerAdSoyad = veteriner.User?.AdSoyad ?? "Veteriner Hekim";
            model.KlinikAcilisSaati = acilis;
            model.KlinikKapanisSaati = kapanis;

            // Müsait seçilen günler için saat aralığı ve klinik saat uyumu kontrolü.
            for (var i = 0; i < model.Gunler.Count; i++)
            {
                var gun = model.Gunler[i];
                gun.GunAdi = GunHelper.TurkceAd(gun.Gun);

                if (!gun.MusaitMi)
                {
                    continue;
                }

                if (gun.BitisSaati <= gun.BaslangicSaati)
                {
                    ModelState.AddModelError($"Gunler[{i}].BitisSaati", $"{gun.GunAdi} için bitiş saati başlangıç saatinden sonra olmalıdır.");
                }

                if (gun.BaslangicSaati < acilis || gun.BitisSaati > kapanis)
                {
                    ModelState.AddModelError($"Gunler[{i}].BaslangicSaati",
                        $"{gun.GunAdi} çalışma saatleri klinik saatleri ({acilis:hh\\:mm} - {kapanis:hh\\:mm}) içinde olmalıdır.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var mevcutMap = veteriner.Musaitlikler.ToDictionary(m => m.Gun);
            foreach (var gun in model.Gunler)
            {
                if (mevcutMap.TryGetValue(gun.Gun, out var kayit))
                {
                    kayit.MusaitMi = gun.MusaitMi;
                    kayit.BaslangicSaati = gun.BaslangicSaati;
                    kayit.BitisSaati = gun.BitisSaati;
                }
                else if (gun.MusaitMi)
                {
                    context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                    {
                        VeterinerId = veteriner.Id,
                        Gun = gun.Gun,
                        BaslangicSaati = gun.BaslangicSaati,
                        BitisSaati = gun.BitisSaati,
                        MusaitMi = true
                    });
                }
            }

            await context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Çalışma ve müsaitlik saatleri başarıyla güncellendi.";
            return RedirectToAction(nameof(Details), new { id = veteriner.Id });
        }

        private bool CanManageMusaitlik(Veteriner veteriner)
        {
            if (User.IsInRole(AppRoles.Admin))
            {
                return true;
            }

            var currentUserId = userManager.GetUserId(User);
            return !string.IsNullOrEmpty(currentUserId) && veteriner.UserId == currentUserId;
        }

        private async Task<List<HizmetSecimItem>> GetHizmetSecenekleriAsync()
        {
            return await context.Hizmetler
                .AsNoTracking()
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetSecimItem
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();
        }

        private async Task<List<int>> FilterValidHizmetIdsAsync(IEnumerable<int>? seciliIdler)
        {
            var idList = seciliIdler?.Distinct().ToList() ?? [];
            if (idList.Count == 0)
            {
                return [];
            }

            return await context.Hizmetler
                .AsNoTracking()
                .Where(h => idList.Contains(h.Id))
                .Select(h => h.Id)
                .ToListAsync();
        }
    }
}
