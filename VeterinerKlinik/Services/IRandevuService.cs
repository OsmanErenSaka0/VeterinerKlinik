using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class RandevuOlusturIstek
    {
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime BaslangicTarihiSaati { get; set; }
        public string? SikayetNotu { get; set; }
    }

    public class RandevuIslemSonucu
    {
        public bool Basarili { get; set; }
        public bool YetkisizMi { get; set; }
        public string? HataMesaji { get; set; }
        public Randevu? Randevu { get; set; }

        public static RandevuIslemSonucu Ok(Randevu? randevu = null) =>
            new() { Basarili = true, Randevu = randevu };

        public static RandevuIslemSonucu Hata(string mesaj) =>
            new() { Basarili = false, HataMesaji = mesaj };

        public static RandevuIslemSonucu Yetkisiz(string mesaj = "Bu işlem için yetkiniz bulunmamaktadır.") =>
            new() { Basarili = false, YetkisizMi = true, HataMesaji = mesaj };
    }

    public interface IRandevuService
    {
        Task<IReadOnlyList<TimeSpan>> GetUygunSaatlerAsync(
            int veterinerId,
            int hizmetId,
            DateTime tarih,
            CancellationToken cancellationToken = default);

        Task<RandevuIslemSonucu> RandevuOlusturAsync(
            RandevuOlusturIstek istek,
            string islemYapanUserId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<RandevuIslemSonucu> DurumGuncelleAsync(
            int randevuId,
            RandevuDurumu yeniDurum,
            string islemYapanUserId,
            bool isAdmin,
            string? muayeneNotu = null,
            CancellationToken cancellationToken = default);

        Task<RandevuIslemSonucu> MuayeneNotuGuncelleAsync(
            int randevuId,
            string muayeneNotu,
            string islemYapanUserId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<RandevuIslemSonucu> IptalEtAsync(
            int randevuId,
            string islemYapanUserId,
            bool isAdmin,
            CancellationToken cancellationToken = default);
    }
}
