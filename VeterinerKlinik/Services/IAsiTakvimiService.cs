using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class AsiKaydiIstek
    {
        public int EvcilHayvanId { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string? Aciklama { get; set; }
    }

    public class AsiIslemSonucu
    {
        public bool Basarili { get; set; }
        public bool YetkisizMi { get; set; }
        public string? HataMesaji { get; set; }
        public AsiKaydi? AsiKaydi { get; set; }

        public static AsiIslemSonucu Ok(AsiKaydi? asiKaydi = null) =>
            new() { Basarili = true, AsiKaydi = asiKaydi };

        public static AsiIslemSonucu Hata(string mesaj) =>
            new() { Basarili = false, HataMesaji = mesaj };

        public static AsiIslemSonucu Yetkisiz(string mesaj = "Bu işlem için yetkiniz bulunmamaktadır.") =>
            new() { Basarili = false, YetkisizMi = true, HataMesaji = mesaj };
    }

    public class AsiListeSonucu
    {
        public bool Basarili { get; set; } = true;
        public bool YetkisizMi { get; set; }
        public string? HataMesaji { get; set; }
        public List<AsiKaydi> Kayitlar { get; set; } = new();
    }

    public interface IAsiTakvimiService
    {
        Task<AsiListeSonucu> GetAsiTakvimiAsync(
            string userId,
            bool isStaff,
            int? evcilHayvanId = null,
            string? filtre = null,
            CancellationToken cancellationToken = default);

        Task<AsiIslemSonucu> AsiEkleAsync(
            AsiKaydiIstek istek,
            CancellationToken cancellationToken = default);

        Task<AsiIslemSonucu> AsiGuncelleAsync(
            int id,
            AsiKaydiIstek istek,
            CancellationToken cancellationToken = default);

        Task<AsiIslemSonucu> AsiSilAsync(
            int id,
            CancellationToken cancellationToken = default);
    }
}
