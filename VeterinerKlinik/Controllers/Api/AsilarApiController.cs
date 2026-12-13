using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/asilar")]
    [Authorize]
    public class AsilarApiController(
        UserManager<ApplicationUser> userManager,
        IAsiTakvimiService asiTakvimiService) : ControllerBase
    {
        // Ortak IAsiTakvimiService üzerinden yetki ve IDOR kontrolüyle aşı kayıtlarını JSON döndürür.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AsiKaydiDto>>> GetAsiTakvimi(
            [FromQuery] int? evcilHayvanId,
            [FromQuery] string? filtre,
            CancellationToken cancellationToken)
        {
            var currentUserId = userManager.GetUserId(User) ?? string.Empty;
            var isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

            var sonuc = await asiTakvimiService.GetAsiTakvimiAsync(
                currentUserId,
                isStaff,
                evcilHayvanId,
                filtre,
                cancellationToken);

            if (!sonuc.Basarili)
            {
                if (sonuc.YetkisizMi)
                {
                    return Forbid();
                }

                return NotFound(new ApiHataDto { Mesaj = sonuc.HataMesaji ?? "Aşı kaydı bulunamadı." });
            }

            var dtoList = sonuc.Kayitlar.Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAdi = a.EvcilHayvan?.Ad ?? string.Empty,
                EvcilHayvanTuru = a.EvcilHayvan?.Tur ?? string.Empty,
                SahipAdSoyad = a.EvcilHayvan?.Sahip?.AdSoyad ?? string.Empty,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                DurumEtiketi = AsiTakvimHelper.DurumEtiketi(a.SonrakiDozTarihi),
                Aciklama = a.Aciklama
            }).ToList();

            return Ok(dtoList);
        }
    }
}
