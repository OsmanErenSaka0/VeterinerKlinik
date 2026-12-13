using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/hekimler")]
    public class HekimlerApiController(ApplicationDbContext context) : ControllerBase
    {
        // Aktif veteriner hekimleri uzmanlık, hizmet ve gün filtreleriyle birlikte JSON döndürür.
        [HttpGet("musaitlik")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<HekimMusaitlikDto>>> GetMusaitlik(
            [FromQuery] string? uzmanlik,
            [FromQuery] int? hizmetId,
            [FromQuery] DayOfWeek? gun,
            CancellationToken cancellationToken)
        {
            var query = context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .Where(v => v.AktifMi);

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var aranan = uzmanlik.Trim();
                query = query.Where(v => v.UzmanlikAlani.Contains(aranan));
            }

            if (hizmetId.HasValue)
            {
                query = query.Where(v => v.VeterinerHizmetler.Any(vh =>
                    vh.HizmetId == hizmetId.Value &&
                    vh.Hizmet != null &&
                    vh.Hizmet.AktifMi));
            }

            if (gun.HasValue)
            {
                query = query.Where(v => v.Musaitlikler.Any(m => m.Gun == gun.Value && m.MusaitMi));
            }

            var veterinerler = await query
                .OrderBy(v => v.User!.Ad)
                .ThenBy(v => v.User!.Soyad)
                .ToListAsync(cancellationToken);

            var sonuc = veterinerler.Select(v => new HekimMusaitlikDto
            {
                Id = v.Id,
                AdSoyad = $"Dr. {v.User?.AdSoyad}".Trim(),
                UzmanlikAlani = v.UzmanlikAlani,
                Hizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null && vh.Hizmet.AktifMi)
                    .OrderBy(vh => vh.Hizmet!.Ad)
                    .Select(vh => new HekimHizmetDto
                    {
                        Id = vh.HizmetId,
                        Ad = vh.Hizmet!.Ad,
                        SureDakika = vh.Hizmet.SureDakika,
                        Ucret = vh.Hizmet.Ucret
                    })
                    .ToList(),
                CalismaGunleri = v.Musaitlikler
                    .Where(m => m.MusaitMi && (!gun.HasValue || m.Gun == gun.Value))
                    .OrderBy(m => GunHelper.SiraNo(m.Gun))
                    .Select(m => new HekimCalismaGunuDto
                    {
                        Gun = m.Gun.ToString(),
                        GunAdi = GunHelper.TurkceAd(m.Gun),
                        BaslangicSaati = m.BaslangicSaati.ToString(@"hh\:mm"),
                        BitisSaati = m.BitisSaati.ToString(@"hh\:mm")
                    })
                    .ToList()
            }).ToList();

            return Ok(sonuc);
        }
    }
}
