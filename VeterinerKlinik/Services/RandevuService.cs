using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class RandevuService(ApplicationDbContext context) : IRandevuService
    {
        private static readonly TimeSpan SlotAdimi = TimeSpan.FromMinutes(15);

        // Seçilen veteriner, hizmet süresi ve tarih için çakışmasız uygun başlangıç saatlerini hesaplar.
        public async Task<IReadOnlyList<TimeSpan>> GetUygunSaatlerAsync(
            int veterinerId,
            int hizmetId,
            DateTime tarih,
            CancellationToken cancellationToken = default)
        {
            var hedefGun = tarih.Date;
            if (hedefGun < DateTime.Today)
            {
                return [];
            }

            var hizmet = await context.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi, cancellationToken);

            if (hizmet == null)
            {
                return [];
            }

            var veterinerHizmetVarMi = await context.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh =>
                    vh.VeterinerId == veterinerId &&
                    vh.HizmetId == hizmetId &&
                    vh.Veteriner != null &&
                    vh.Veteriner.AktifMi, cancellationToken);

            if (!veterinerHizmetVarMi)
            {
                return [];
            }

            var musaitlik = await context.VeterinerMusaitlikler
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.VeterinerId == veterinerId &&
                    m.Gun == hedefGun.DayOfWeek &&
                    m.MusaitMi, cancellationToken);

            if (musaitlik == null || musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
            {
                return [];
            }

            var gunSonu = hedefGun.AddDays(1);
            var doluRandevular = await context.Randevular
                .AsNoTracking()
                .Where(r =>
                    r.VeterinerId == veterinerId &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.BaslangicTarihiSaati < gunSonu &&
                    r.BitisTarihiSaati > hedefGun)
                .Select(r => new { r.BaslangicTarihiSaati, r.BitisTarihiSaati })
                .ToListAsync(cancellationToken);

            var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);
            var simdi = DateTime.Now;
            var uygunSaatler = new List<TimeSpan>();

            for (var saat = musaitlik.BaslangicSaati; saat + hizmetSuresi <= musaitlik.BitisSaati; saat += SlotAdimi)
            {
                var adayBaslangic = hedefGun.Add(saat);
                if (adayBaslangic <= simdi)
                {
                    continue;
                }

                var adayBitis = adayBaslangic.Add(hizmetSuresi);
                var cakisiyorMu = doluRandevular.Any(r =>
                    adayBaslangic < r.BitisTarihiSaati &&
                    adayBitis > r.BaslangicTarihiSaati);

                if (!cakisiyorMu)
                {
                    uygunSaatler.Add(saat);
                }
            }

            return uygunSaatler;
        }

        // Tüm iş kuralları, sahiplik (IDOR) ve saat çakışma kontrolleriyle yeni randevu oluşturur.
        public async Task<RandevuIslemSonucu> RandevuOlusturAsync(
            RandevuOlusturIstek istek,
            string islemYapanUserId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var hayvan = await context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == istek.EvcilHayvanId, cancellationToken);

            if (hayvan == null)
            {
                return RandevuIslemSonucu.Hata("Seçilen evcil hayvan bulunamadı.");
            }

            // IDOR koruması: Üye yalnızca kendi evcil hayvanı için randevu alabilir.
            if (!isAdmin && hayvan.SahipId != islemYapanUserId)
            {
                return RandevuIslemSonucu.Yetkisiz("Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz.");
            }

            var hizmet = await context.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == istek.HizmetId && h.AktifMi, cancellationToken);

            if (hizmet == null)
            {
                return RandevuIslemSonucu.Hata("Seçilen hizmet aktif değil veya bulunamadı.");
            }

            var veterinerHizmetVarMi = await context.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh =>
                    vh.VeterinerId == istek.VeterinerId &&
                    vh.HizmetId == istek.HizmetId &&
                    vh.Veteriner != null &&
                    vh.Veteriner.AktifMi, cancellationToken);

            if (!veterinerHizmetVarMi)
            {
                return RandevuIslemSonucu.Hata("Seçilen veteriner hekim bu hizmeti vermemektedir veya aktif değildir.");
            }

            var baslangic = istek.BaslangicTarihiSaati;
            if (baslangic <= DateTime.Now)
            {
                return RandevuIslemSonucu.Hata("Geçmiş bir tarih veya saat için randevu alınamaz.");
            }

            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (bitis.Date != baslangic.Date)
            {
                return RandevuIslemSonucu.Hata("Randevu bitiş saati aynı gün içinde kalmalıdır.");
            }

            var musaitlik = await context.VeterinerMusaitlikler
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.VeterinerId == istek.VeterinerId &&
                    m.Gun == baslangic.DayOfWeek &&
                    m.MusaitMi, cancellationToken);

            if (musaitlik == null ||
                baslangic.TimeOfDay < musaitlik.BaslangicSaati ||
                bitis.TimeOfDay > musaitlik.BitisSaati)
            {
                return RandevuIslemSonucu.Hata("Seçilen saat veteriner hekimin çalışma saatleri dışındadır.");
            }

            // Hekimin aynı saat aralığında başka aktif randevusu var mı kontrol et.
            var hekimCakisiyorMu = await context.Randevular
                .AsNoTracking()
                .AnyAsync(r =>
                    r.VeterinerId == istek.VeterinerId &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    baslangic < r.BitisTarihiSaati &&
                    bitis > r.BaslangicTarihiSaati, cancellationToken);

            if (hekimCakisiyorMu)
            {
                return RandevuIslemSonucu.Hata("Seçilen saat aralığında veteriner hekimin başka bir randevusu bulunmaktadır.");
            }

            // Aynı evcil hayvan için çakışan başka bir randevu var mı kontrol et.
            var hayvanCakisiyorMu = await context.Randevular
                .AsNoTracking()
                .AnyAsync(r =>
                    r.EvcilHayvanId == istek.EvcilHayvanId &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    baslangic < r.BitisTarihiSaati &&
                    bitis > r.BaslangicTarihiSaati, cancellationToken);

            if (hayvanCakisiyorMu)
            {
                return RandevuIslemSonucu.Hata("Bu evcil hayvanın seçilen saat aralığında zaten başka bir randevusu var.");
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = istek.EvcilHayvanId,
                VeterinerId = istek.VeterinerId,
                HizmetId = istek.HizmetId,
                BaslangicTarihiSaati = baslangic,
                BitisTarihiSaati = bitis,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                SikayetNotu = istek.SikayetNotu?.Trim(),
                OlusturulmaTarihi = DateTime.UtcNow
            };

            context.Randevular.Add(randevu);
            await context.SaveChangesAsync(cancellationToken);

            return RandevuIslemSonucu.Ok(randevu);
        }

        // Randevu durumunu (Onaylandi, Reddedildi, Tamamlandi) rol ve sahiplik kontrolüyle günceller.
        public async Task<RandevuIslemSonucu> DurumGuncelleAsync(
            int randevuId,
            RandevuDurumu yeniDurum,
            string islemYapanUserId,
            bool isAdmin,
            string? muayeneNotu = null,
            CancellationToken cancellationToken = default)
        {
            var randevu = await context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId, cancellationToken);

            if (randevu == null)
            {
                return RandevuIslemSonucu.Hata("Randevu bulunamadı.");
            }

            // IDOR koruması: Veteriner yalnızca kendisine atanan randevuyu yönetebilir.
            if (!isAdmin && randevu.Veteriner?.UserId != islemYapanUserId)
            {
                return RandevuIslemSonucu.Yetkisiz("Yalnızca size atanan randevuların durumunu değiştirebilirsiniz.");
            }

            if (yeniDurum == RandevuDurumu.Onaylandi)
            {
                if (randevu.Durum != RandevuDurumu.Bekliyor)
                {
                    return RandevuIslemSonucu.Hata("Yalnızca beklemedeki randevular onaylanabilir.");
                }

                var onayliCakismaVarMi = await context.Randevular
                    .AsNoTracking()
                    .AnyAsync(r =>
                        r.Id != randevu.Id &&
                        r.VeterinerId == randevu.VeterinerId &&
                        r.Durum == RandevuDurumu.Onaylandi &&
                        randevu.BaslangicTarihiSaati < r.BitisTarihiSaati &&
                        randevu.BitisTarihiSaati > r.BaslangicTarihiSaati, cancellationToken);

                if (onayliCakismaVarMi)
                {
                    return RandevuIslemSonucu.Hata("Bu saat aralığında onaylı başka bir randevu olduğu için onaylanamadı.");
                }
            }
            else if (yeniDurum == RandevuDurumu.Reddedildi)
            {
                if (randevu.Durum == RandevuDurumu.Tamamlandi)
                {
                    return RandevuIslemSonucu.Hata("Tamamlanmış bir randevu reddedilemez.");
                }
            }
            else if (yeniDurum == RandevuDurumu.Tamamlandi)
            {
                if (randevu.Durum != RandevuDurumu.Onaylandi)
                {
                    return RandevuIslemSonucu.Hata("Yalnızca onaylanmış randevular tamamlanabilir.");
                }

                if (string.IsNullOrWhiteSpace(muayeneNotu))
                {
                    return RandevuIslemSonucu.Hata("Randevuyu tamamlamak için muayene notu girilmelidir.");
                }

                if (muayeneNotu.Trim().Length > 1000)
                {
                    return RandevuIslemSonucu.Hata("Muayene notu en fazla 1000 karakter olabilir.");
                }

                randevu.MuayeneNotu = muayeneNotu.Trim();
            }
            else
            {
                return RandevuIslemSonucu.Hata("Geçersiz randevu durum geçişi.");
            }

            randevu.Durum = yeniDurum;
            await context.SaveChangesAsync(cancellationToken);
            return RandevuIslemSonucu.Ok(randevu);
        }

        // Tamamlanmış randevunun muayene notunu yetki ve sahiplik kontrolüyle günceller.
        public async Task<RandevuIslemSonucu> MuayeneNotuGuncelleAsync(
            int randevuId,
            string muayeneNotu,
            string islemYapanUserId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var randevu = await context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId, cancellationToken);

            if (randevu == null)
            {
                return RandevuIslemSonucu.Hata("Randevu bulunamadı.");
            }

            if (!isAdmin && randevu.Veteriner?.UserId != islemYapanUserId)
            {
                return RandevuIslemSonucu.Yetkisiz("Yalnızca size atanan randevunun muayene notunu düzenleyebilirsiniz.");
            }

            if (randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                return RandevuIslemSonucu.Hata("Muayene notu yalnızca tamamlanmış randevularda güncellenebilir.");
            }

            if (string.IsNullOrWhiteSpace(muayeneNotu))
            {
                return RandevuIslemSonucu.Hata("Muayene notu boş bırakılamaz.");
            }

            if (muayeneNotu.Trim().Length > 1000)
            {
                return RandevuIslemSonucu.Hata("Muayene notu en fazla 1000 karakter olabilir.");
            }

            randevu.MuayeneNotu = muayeneNotu.Trim();
            await context.SaveChangesAsync(cancellationToken);
            return RandevuIslemSonucu.Ok(randevu);
        }

        // Beklemedeki randevuyu hayvan sahibi veya Admin iptal edebilir.
        public async Task<RandevuIslemSonucu> IptalEtAsync(
            int randevuId,
            string islemYapanUserId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var randevu = await context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId, cancellationToken);

            if (randevu == null)
            {
                return RandevuIslemSonucu.Hata("Randevu bulunamadı.");
            }

            if (!isAdmin && randevu.EvcilHayvan?.SahipId != islemYapanUserId)
            {
                return RandevuIslemSonucu.Yetkisiz("Yalnızca kendi randevunuzu iptal edebilirsiniz.");
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuIslemSonucu.Hata("Yalnızca onay bekleyen randevular iptal edilebilir.");
            }

            context.Randevular.Remove(randevu);
            await context.SaveChangesAsync(cancellationToken);
            return RandevuIslemSonucu.Ok();
        }
    }
}
