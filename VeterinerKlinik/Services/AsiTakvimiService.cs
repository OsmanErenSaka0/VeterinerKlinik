using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class AsiTakvimiService(ApplicationDbContext context) : IAsiTakvimiService
    {
        // Rol ve IDOR kontrolüyle evcil hayvan aşı geçmişi ve yaklaşan aşı takvimini döndürür.
        public async Task<AsiListeSonucu> GetAsiTakvimiAsync(
            string userId,
            bool isStaff,
            int? evcilHayvanId = null,
            string? filtre = null,
            CancellationToken cancellationToken = default)
        {
            if (evcilHayvanId.HasValue)
            {
                var hayvan = await context.EvcilHayvanlar
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value, cancellationToken);

                if (hayvan == null)
                {
                    return new AsiListeSonucu
                    {
                        Basarili = false,
                        HataMesaji = "Evcil hayvan bulunamadı."
                    };
                }

                // IDOR koruması: Üye başka bir üyenin evcil hayvanının aşı takvimini sorgulayamaz.
                if (!isStaff && hayvan.SahipId != userId)
                {
                    return new AsiListeSonucu
                    {
                        Basarili = false,
                        YetkisizMi = true,
                        HataMesaji = "Yalnızca kendi evcil hayvanınızın aşı takvimini görüntüleyebilirsiniz."
                    };
                }
            }

            var query = context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan!)
                    .ThenInclude(e => e.Sahip)
                .AsQueryable();

            if (!isStaff)
            {
                query = query.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);
            }

            if (evcilHayvanId.HasValue)
            {
                query = query.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
            }

            var bugun = DateTime.Today;
            var otuzGunSonra = bugun.AddDays(30);
            var temizFiltre = filtre?.Trim().ToLowerInvariant();

            if (temizFiltre == "yaklasan")
            {
                query = query
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value <= otuzGunSonra)
                    .OrderBy(a => a.SonrakiDozTarihi);
            }
            else if (temizFiltre == "planli")
            {
                query = query
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                    .OrderBy(a => a.SonrakiDozTarihi);
            }
            else if (temizFiltre == "gecikmis")
            {
                query = query
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun)
                    .OrderBy(a => a.SonrakiDozTarihi);
            }
            else
            {
                query = query
                    .OrderByDescending(a => a.YapildigiTarih)
                    .ThenByDescending(a => a.Id);
            }

            var kayitlar = await query.ToListAsync(cancellationToken);
            return new AsiListeSonucu { Basarili = true, Kayitlar = kayitlar };
        }

        public async Task<AsiIslemSonucu> AsiEkleAsync(
            AsiKaydiIstek istek,
            CancellationToken cancellationToken = default)
        {
            var dogrulamaHatasi = await ValidateIstekAsync(istek, cancellationToken);
            if (dogrulamaHatasi != null)
            {
                return AsiIslemSonucu.Hata(dogrulamaHatasi);
            }

            var asi = new AsiKaydi
            {
                EvcilHayvanId = istek.EvcilHayvanId,
                AsiAdi = istek.AsiAdi.Trim(),
                YapildigiTarih = istek.YapildigiTarih.Date,
                SonrakiDozTarihi = istek.SonrakiDozTarihi?.Date,
                Aciklama = istek.Aciklama?.Trim()
            };

            context.AsiKayitlari.Add(asi);
            await context.SaveChangesAsync(cancellationToken);
            return AsiIslemSonucu.Ok(asi);
        }

        public async Task<AsiIslemSonucu> AsiGuncelleAsync(
            int id,
            AsiKaydiIstek istek,
            CancellationToken cancellationToken = default)
        {
            var asi = await context.AsiKayitlari.FindAsync([id], cancellationToken);
            if (asi == null)
            {
                return AsiIslemSonucu.Hata("Aşı kaydı bulunamadı.");
            }

            var dogrulamaHatasi = await ValidateIstekAsync(istek, cancellationToken);
            if (dogrulamaHatasi != null)
            {
                return AsiIslemSonucu.Hata(dogrulamaHatasi);
            }

            asi.EvcilHayvanId = istek.EvcilHayvanId;
            asi.AsiAdi = istek.AsiAdi.Trim();
            asi.YapildigiTarih = istek.YapildigiTarih.Date;
            asi.SonrakiDozTarihi = istek.SonrakiDozTarihi?.Date;
            asi.Aciklama = istek.Aciklama?.Trim();

            await context.SaveChangesAsync(cancellationToken);
            return AsiIslemSonucu.Ok(asi);
        }

        public async Task<AsiIslemSonucu> AsiSilAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var asi = await context.AsiKayitlari.FindAsync([id], cancellationToken);
            if (asi == null)
            {
                return AsiIslemSonucu.Hata("Aşı kaydı bulunamadı.");
            }

            context.AsiKayitlari.Remove(asi);
            await context.SaveChangesAsync(cancellationToken);
            return AsiIslemSonucu.Ok();
        }

        private async Task<string?> ValidateIstekAsync(AsiKaydiIstek istek, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(istek.AsiAdi))
            {
                return "Aşı adı zorunludur.";
            }

            if (istek.AsiAdi.Trim().Length > 100)
            {
                return "Aşı adı en fazla 100 karakter olabilir.";
            }

            if (!await context.EvcilHayvanlar.AnyAsync(e => e.Id == istek.EvcilHayvanId, cancellationToken))
            {
                return "Seçilen evcil hayvan bulunamadı.";
            }

            if (istek.YapildigiTarih.Date > DateTime.Today)
            {
                return "Aşının yapıldığı tarih bugünden ileri bir tarih olamaz.";
            }

            if (istek.SonrakiDozTarihi.HasValue && istek.SonrakiDozTarihi.Value.Date <= istek.YapildigiTarih.Date)
            {
                return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
            }

            if (istek.Aciklama != null && istek.Aciklama.Trim().Length > 500)
            {
                return "Açıklama en fazla 500 karakter olabilir.";
            }

            return null;
        }
    }
}
