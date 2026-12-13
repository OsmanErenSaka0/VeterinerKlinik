using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/randevular")]
    public class RandevularApiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IRandevuService randevuService) : ControllerBase
    {
        // Seçilen veteriner, hizmet ve tarih için çakışmasız uygun saatleri döndürür.
        [HttpGet("uygun-saatler")]
        [AllowAnonymous]
        public async Task<ActionResult<UygunSaatlerYanitDto>> GetUygunSaatler(
            [FromQuery] int veterinerId,
            [FromQuery] int hizmetId,
            [FromQuery] DateTime? tarih,
            CancellationToken cancellationToken)
        {
            if (veterinerId <= 0 || hizmetId <= 0 || !tarih.HasValue)
            {
                return BadRequest(new ApiHataDto
                {
                    Mesaj = "veterinerId, hizmetId ve tarih parametreleri zorunludur."
                });
            }

            var saatler = await randevuService.GetUygunSaatlerAsync(
                veterinerId,
                hizmetId,
                tarih.Value,
                cancellationToken);

            return Ok(new UygunSaatlerYanitDto
            {
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                Tarih = tarih.Value.ToString("yyyy-MM-dd"),
                UygunSaatler = saatler.Select(s => s.ToString(@"hh\:mm")).ToList()
            });
        }

        // Rol ve sahiplik kurallarına göre kullanıcının yetkili olduğu randevuları LINQ filtreleriyle listeler.
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<RandevuDto>>> GetRandevular(
            [FromQuery] RandevuDurumu? durum,
            [FromQuery] DateTime? baslangic,
            [FromQuery] DateTime? bitis,
            CancellationToken cancellationToken)
        {
            if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
            {
                return BadRequest(new ApiHataDto { Mesaj = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });
            }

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

            var liste = await query
                .OrderByDescending(r => r.BaslangicTarihiSaati)
                .ToListAsync(cancellationToken);

            return Ok(liste.Select(MapToDto));
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<ActionResult<RandevuDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var randevu = await context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan!)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Veteriner!)
                    .ThenInclude(v => v.User)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            if (randevu == null)
            {
                return NotFound(new ApiHataDto { Mesaj = "Randevu bulunamadı." });
            }

            var currentUserId = userManager.GetUserId(User);
            var canView = User.IsInRole(AppRoles.Admin) ||
                (User.IsInRole(AppRoles.Veteriner) && randevu.Veteriner?.UserId == currentUserId) ||
                randevu.EvcilHayvan?.SahipId == currentUserId;

            if (!canView)
            {
                return Forbid();
            }

            return Ok(MapToDto(randevu));
        }

        [HttpPost]
        [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
        public async Task<ActionResult<RandevuDto>> Create(
            [FromBody] RandevuOlusturApiDto model,
            CancellationToken cancellationToken)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var isAdmin = User.IsInRole(AppRoles.Admin);

            var sonuc = await randevuService.RandevuOlusturAsync(new RandevuOlusturIstek
            {
                EvcilHayvanId = model.EvcilHayvanId,
                VeterinerId = model.VeterinerId,
                HizmetId = model.HizmetId,
                BaslangicTarihiSaati = model.BaslangicTarihiSaati,
                SikayetNotu = model.SikayetNotu
            }, currentUserId, isAdmin, cancellationToken);

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                return BadRequest(new ApiHataDto { Mesaj = sonuc.HataMesaji ?? "Randevu oluşturulamadı." });
            }

            var detay = await context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan!)
                    .ThenInclude(e => e.Sahip)
                .Include(r => r.Veteriner!)
                    .ThenInclude(v => v.User)
                .Include(r => r.Hizmet)
                .FirstAsync(r => r.Id == sonuc.Randevu!.Id, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = detay.Id }, MapToDto(detay));
        }

        private static RandevuDto MapToDto(Randevu r) => new()
        {
            Id = r.Id,
            EvcilHayvanId = r.EvcilHayvanId,
            EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? string.Empty,
            SahipAdSoyad = r.EvcilHayvan?.Sahip?.AdSoyad ?? string.Empty,
            VeterinerId = r.VeterinerId,
            VeterinerAdSoyad = $"Dr. {r.Veteriner?.User?.AdSoyad}".Trim(),
            HizmetId = r.HizmetId,
            HizmetAdi = r.Hizmet?.Ad ?? string.Empty,
            BaslangicTarihiSaati = r.BaslangicTarihiSaati,
            BitisTarihiSaati = r.BitisTarihiSaati,
            Ucret = r.Ucret,
            Durum = r.Durum.ToString(),
            DurumAdi = RandevuDurumHelper.TurkceAd(r.Durum),
            SikayetNotu = r.SikayetNotu,
            MuayeneNotu = r.MuayeneNotu
        };
    }
}
