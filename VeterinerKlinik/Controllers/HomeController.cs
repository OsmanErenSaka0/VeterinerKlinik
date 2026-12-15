using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class HomeController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager) : Controller
    {
        // Oturum açan kullanıcının rolüne göre özelleştirilmiş ana sayfa verilerini hazırlar.
        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeIndexViewModel
            {
                Klinik = await context.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
                AktifHizmetSayisi = await context.Hizmetler.CountAsync(h => h.AktifMi),
                AktifVeterinerSayisi = await context.Veterinerler.CountAsync(v => v.AktifMi)
            };

            if (User.Identity?.IsAuthenticated != true)
            {
                viewModel.Hizmetler = await context.Hizmetler
                    .AsNoTracking()
                    .Where(h => h.AktifMi)
                    .OrderBy(h => h.Ad)
                    .Take(6)
                    .ToListAsync();

                return View(viewModel);
            }

            var currentUser = await userManager.GetUserAsync(User);
            viewModel.KullaniciAdSoyad = currentUser != null
                ? $"{currentUser.Ad} {currentUser.Soyad}".Trim()
                : (User.Identity?.Name ?? string.Empty);

            if (User.IsInRole(AppRoles.Admin))
            {
                await DoldurAdminOzetiAsync(viewModel);
            }
            else if (User.IsInRole(AppRoles.Veteriner) && currentUser != null)
            {
                await DoldurVeterinerOzetiAsync(viewModel, currentUser.Id);
            }
            else if (currentUser != null)
            {
                await DoldurUyeOzetiAsync(viewModel, currentUser.Id);
            }

            return View(viewModel);
        }

        // Admin için ciro, hizmet bazlı gelir dağılımı ve son randevu özetini hesaplar.
        private async Task DoldurAdminOzetiAsync(HomeIndexViewModel viewModel)
        {
            var simdi = DateTime.Now;
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);

            viewModel.ToplamCiro = await context.Randevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
                .SumAsync(r => (decimal?)r.Ucret) ?? 0m;

            viewModel.BuAyCiro = await context.Randevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi &&
                            r.BaslangicTarihiSaati >= ayBasi &&
                            r.BaslangicTarihiSaati < sonrakiAyBasi)
                .SumAsync(r => (decimal?)r.Ucret) ?? 0m;

            viewModel.PlanliCiro = await context.Randevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                .SumAsync(r => (decimal?)r.Ucret) ?? 0m;

            viewModel.TamamlananRandevuSayisi = await context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi);

            viewModel.BekleyenRandevuSayisi = await context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

            viewModel.OnayliRandevuSayisi = await context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Onaylandi);

            viewModel.ToplamEvcilHayvanSayisi = await context.EvcilHayvanlar.CountAsync();
            viewModel.ToplamUyeSayisi = (await userManager.GetUsersInRoleAsync(AppRoles.Uye)).Count;

            var hizmetGruplari = await context.Randevular
                .AsNoTracking()
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new
                {
                    HizmetAd = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamTutar = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.ToplamTutar)
                .ToListAsync();

            var toplamCiro = viewModel.ToplamCiro;
            viewModel.HizmetCiroDagilimi = hizmetGruplari.Select(x => new HizmetCiroItem
            {
                HizmetAd = x.HizmetAd,
                RandevuSayisi = x.RandevuSayisi,
                ToplamTutar = x.ToplamTutar,
                Yuzde = toplamCiro > 0 ? (int)Math.Round(x.ToplamTutar / toplamCiro * 100m) : 0
            }).ToList();

            // Onay bekleyen randevuları en üstte, ardından en güncel randevuları listeler.
            viewModel.AdminSonRandevular = await context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Hizmet)
                .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
                .ThenByDescending(r => r.BaslangicTarihiSaati)
                .Take(8)
                .ToListAsync();
        }

        // Veteriner hekimin haftalık çalışma takvimini ve kendisine ait randevuları getirir.
        private async Task DoldurVeterinerOzetiAsync(HomeIndexViewModel viewModel, string userId)
        {
            var veteriner = await context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (veteriner == null)
            {
                return;
            }

            viewModel.VeterinerId = veteriner.Id;
            viewModel.VeterinerUzmanlik = veteriner.UzmanlikAlani;

            var musaitlikSozluk = veteriner.Musaitlikler.ToDictionary(m => m.Gun);
            viewModel.VeterinerTakvimi = GunHelper.HaftaSirasi.Select(gun =>
            {
                musaitlikSozluk.TryGetValue(gun, out var kayit);
                return new GunMusaitlikItem
                {
                    Gun = gun,
                    GunAdi = GunHelper.TurkceAd(gun),
                    MusaitMi = kayit?.MusaitMi ?? false,
                    BaslangicSaati = kayit?.BaslangicSaati ?? TimeSpan.Zero,
                    BitisSaati = kayit?.BitisSaati ?? TimeSpan.Zero
                };
            }).ToList();

            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);

            viewModel.VeterinerBugunkuRandevuSayisi = await context.Randevular
                .CountAsync(r => r.VeterinerId == veteriner.Id &&
                                 r.BaslangicTarihiSaati >= bugun &&
                                 r.BaslangicTarihiSaati < yarin &&
                                 r.Durum != RandevuDurumu.Reddedildi);

            viewModel.VeterinerBekleyenRandevuSayisi = await context.Randevular
                .CountAsync(r => r.VeterinerId == veteriner.Id &&
                                 r.Durum == RandevuDurumu.Bekliyor);

            // Bugün ve yaklaşan randevuları en yakından uzağa, geçmiş olanları en güncelden eskiye sıralar.
            var vetRandevular = await context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veteriner.Id)
                .ToListAsync();

            viewModel.VeterinerRandevular = vetRandevular
                .Where(r => r.BaslangicTarihiSaati >= bugun)
                .OrderBy(r => r.BaslangicTarihiSaati)
                .Concat(vetRandevular
                    .Where(r => r.BaslangicTarihiSaati < bugun)
                    .OrderByDescending(r => r.BaslangicTarihiSaati))
                .Take(10)
                .ToList();
        }

        // Üyenin sahip olduğu evcil hayvanları ve kendi randevularını getirir.
        private async Task DoldurUyeOzetiAsync(HomeIndexViewModel viewModel, string userId)
        {
            viewModel.UyeEvcilHayvanlar = await context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => e.SahipId == userId)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            var simdi = DateTime.Now;
            viewModel.UyeYaklasanRandevuSayisi = await context.Randevular
                .CountAsync(r => r.EvcilHayvan!.SahipId == userId &&
                                 r.BaslangicTarihiSaati >= simdi &&
                                 r.Durum != RandevuDurumu.Reddedildi);

            var uyeRandevular = await context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvan!.SahipId == userId)
                .ToListAsync();

            viewModel.UyeRandevular = uyeRandevular
                .Where(r => r.BaslangicTarihiSaati >= simdi)
                .OrderBy(r => r.BaslangicTarihiSaati)
                .Concat(uyeRandevular
                    .Where(r => r.BaslangicTarihiSaati < simdi)
                    .OrderByDescending(r => r.BaslangicTarihiSaati))
                .Take(10)
                .ToList();
        }

        public async Task<IActionResult> Privacy()
        {
            var klinik = await context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
            return View(klinik);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
