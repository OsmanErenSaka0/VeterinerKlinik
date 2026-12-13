using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class ApiHataDto
    {
        public string Mesaj { get; set; } = string.Empty;
    }

    public class HekimHizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class HekimCalismaGunuDto
    {
        public string Gun { get; set; } = string.Empty;
        public string GunAdi { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
    }

    public class HekimMusaitlikDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<HekimHizmetDto> Hizmetler { get; set; } = new();
        public List<HekimCalismaGunuDto> CalismaGunleri { get; set; } = new();
    }

    public class UygunSaatlerYanitDto
    {
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public string Tarih { get; set; } = string.Empty;
        public List<string> UygunSaatler { get; set; } = new();
    }

    public class RandevuOlusturApiDto
    {
        [Required(ErrorMessage = "EvcilHayvanId alanı zorunludur.")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "VeterinerId alanı zorunludur.")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "HizmetId alanı zorunludur.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "BaslangicTarihiSaati alanı zorunludur.")]
        public DateTime BaslangicTarihiSaati { get; set; }

        [StringLength(500)]
        public string? SikayetNotu { get; set; }
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string SahipAdSoyad { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public DateTime BaslangicTarihiSaati { get; set; }
        public DateTime BitisTarihiSaati { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string DurumAdi { get; set; } = string.Empty;
        public string? SikayetNotu { get; set; }
        public string? MuayeneNotu { get; set; }
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string EvcilHayvanTuru { get; set; } = string.Empty;
        public string SahipAdSoyad { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public string YapildigiTarih { get; set; } = string.Empty;
        public string? SonrakiDozTarihi { get; set; }
        public string DurumEtiketi { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
    }

    public class HekimRaporKirilimDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public int ToplamRandevu { get; set; }
        public int TamamlananRandevu { get; set; }
        public decimal GerceklesenCiro { get; set; }
    }

    public class HizmetRaporKirilimDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int TalepSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public decimal GerceklesenCiro { get; set; }
    }

    public class RaporOzetDto
    {
        public string? BaslangicTarihi { get; set; }
        public string? BitisTarihi { get; set; }
        public int ToplamRandevu { get; set; }
        public int BekleyenSayisi { get; set; }
        public int OnaylananSayisi { get; set; }
        public int ReddedilenSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public decimal GerceklesenCiro { get; set; }
        public decimal BeklenenOnayliCiro { get; set; }
        public List<HekimRaporKirilimDto> HekimKirilimi { get; set; } = new();
        public List<HizmetRaporKirilimDto> HizmetKirilimi { get; set; } = new();
    }
}
