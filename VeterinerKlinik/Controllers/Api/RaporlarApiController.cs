using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/raporlar")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public class RaporlarApiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager) : ControllerBase
    {
        // Tarih aralığı, veteriner ve hizmet filtrelerine göre LINQ ile randevu ve ciro raporu üretir.
        [HttpGet("ozet")]
        public async Task<ActionResult<RaporOzetDto>> GetOzet(
            [FromQuery] DateTime? baslangic,
            [FromQuery] DateTime? bitis,
            [FromQuery] int? veterinerId,
            [FromQuery] int? hizmetId,
            CancellationToken cancellationToken)
        {
            if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
            {
                return BadRequest(new ApiHataDto { Mesaj = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });
            }

            var isAdmin = User.IsInRole(AppRoles.Admin);
            if (!isAdmin)
            {
                // Veteriner rolündeki kullanıcı yalnızca kendi randevu ve ciro raporunu görebilir.
                var currentUserId = userManager.GetUserId(User);
                var kendiVet = await context.Veterinerler
                    .AsNoTracking()
                    .FirstOrDefaultAsync(v => v.UserId == currentUserId, cancellationToken);

                if (kendiVet == null)
                {
                    return Forbid();
                }

                if (veterinerId.HasValue && veterinerId.Value != kendiVet.Id)
                {
                    return Forbid();
                }

                veterinerId = kendiVet.Id;
            }

            var query = context.Randevular
                .AsNoTracking()
                .Include(r => r.Veteriner!)
                    .ThenInclude(v => v.User)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (baslangic.HasValue)
            {
                var basTarih = baslangic.Value.Date;
                query = query.Where(r => r.BaslangicTarihiSaati >= basTarih);
            }

            if (bitis.HasValue)
            {
                var bitSon = bitis.Value.Date.AddDays(1);
                query = query.Where(r => r.BaslangicTarihiSaati < bitSon);
            }

            if (veterinerId.HasValue)
            {
                query = query.Where(r => r.VeterinerId == veterinerId.Value);
            }

            if (hizmetId.HasValue)
            {
                query = query.Where(r => r.HizmetId == hizmetId.Value);
            }

            var kayitlar = await query.ToListAsync(cancellationToken);

            var hekimKirilimi = kayitlar
                .GroupBy(r => new
                {
                    r.VeterinerId,
                    AdSoyad = $"Dr. {r.Veteriner?.User?.AdSoyad}".Trim(),
                    Uzmanlik = r.Veteriner?.UzmanlikAlani ?? string.Empty
                })
                .Select(g => new HekimRaporKirilimDto
                {
                    VeterinerId = g.Key.VeterinerId,
                    VeterinerAdSoyad = g.Key.AdSoyad,
                    UzmanlikAlani = g.Key.Uzmanlik,
                    ToplamRandevu = g.Count(),
                    TamamlananRandevu = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                    GerceklesenCiro = g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)
                })
                .OrderByDescending(x => x.GerceklesenCiro)
                .ThenByDescending(x => x.ToplamRandevu)
                .ToList();

            var hizmetKirilimi = kayitlar
                .GroupBy(r => new
                {
                    r.HizmetId,
                    HizmetAdi = r.Hizmet?.Ad ?? string.Empty
                })
                .Select(g => new HizmetRaporKirilimDto
                {
                    HizmetId = g.Key.HizmetId,
                    HizmetAdi = g.Key.HizmetAdi,
                    TalepSayisi = g.Count(),
                    TamamlananSayisi = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                    GerceklesenCiro = g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)
                })
                .OrderByDescending(x => x.TalepSayisi)
                .ThenByDescending(x => x.GerceklesenCiro)
                .ToList();

            var ozet = new RaporOzetDto
            {
                BaslangicTarihi = baslangic?.ToString("yyyy-MM-dd"),
                BitisTarihi = bitis?.ToString("yyyy-MM-dd"),
                ToplamRandevu = kayitlar.Count,
                BekleyenSayisi = kayitlar.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                OnaylananSayisi = kayitlar.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                ReddedilenSayisi = kayitlar.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                TamamlananSayisi = kayitlar.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                GerceklesenCiro = kayitlar.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
                BeklenenOnayliCiro = kayitlar.Where(r => r.Durum == RandevuDurumu.Onaylandi).Sum(r => r.Ucret),
                HekimKirilimi = hekimKirilimi,
                HizmetKirilimi = hizmetKirilimi
            };

            return Ok(ozet);
        }
    }
}
