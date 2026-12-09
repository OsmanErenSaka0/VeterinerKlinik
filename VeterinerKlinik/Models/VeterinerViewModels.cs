using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public static class GunHelper
    {
        public static readonly DayOfWeek[] HaftaSirasi =
        [
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday
        ];

        // DayOfWeek değerini Türkçe gün adına dönüştürür.
        public static string TurkceAd(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => gun.ToString()
        };

        // Pazartesi = 0 olacak şekilde haftalık sıralama indeksi döndürür.
        public static int SiraNo(DayOfWeek gun) => gun == DayOfWeek.Sunday ? 6 : (int)gun - 1;
    }

    public class HizmetSecimItem
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class VeterinerCreateViewModel
    {
        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta alanı zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Şifre alanı zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Geçici Şifre")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Biyografi")]
        public string? Biyografi { get; set; }

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetIdler { get; set; } = new();

        public List<HizmetSecimItem> TumHizmetler { get; set; } = new();
    }

    public class VeterinerEditViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "E-posta alanı zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Biyografi")]
        public string? Biyografi { get; set; }

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetIdler { get; set; } = new();

        public List<HizmetSecimItem> TumHizmetler { get; set; } = new();
    }

    public class GunMusaitlikItem
    {
        public DayOfWeek Gun { get; set; }
        public string GunAdi { get; set; } = string.Empty;
        public bool MusaitMi { get; set; }
        public TimeSpan BaslangicSaati { get; set; }
        public TimeSpan BitisSaati { get; set; }
    }

    public class VeterinerMusaitlikViewModel
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public TimeSpan KlinikAcilisSaati { get; set; }
        public TimeSpan KlinikKapanisSaati { get; set; }
        public List<GunMusaitlikItem> Gunler { get; set; } = new();
    }
}
