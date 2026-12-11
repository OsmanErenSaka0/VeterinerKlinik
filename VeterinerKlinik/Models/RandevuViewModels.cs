using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Models
{
    public static class RandevuDurumHelper
    {
        public static string TurkceAd(RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "Onay Bekliyor",
            RandevuDurumu.Onaylandi => "Onaylandı",
            RandevuDurumu.Reddedildi => "Reddedildi",
            RandevuDurumu.Tamamlandi => "Tamamlandı",
            _ => durum.ToString()
        };

        public static string RozetSinifi(RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "bg-warning text-dark",
            RandevuDurumu.Onaylandi => "bg-success",
            RandevuDurumu.Reddedildi => "bg-danger",
            RandevuDurumu.Tamamlandi => "bg-primary",
            _ => "bg-secondary"
        };
    }

    public class RandevuCreateViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Display(Name = "Veteriner Hekim")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih seçimi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Saat seçimi zorunludur.")]
        [Display(Name = "Uygun Saat")]
        public string? Saat { get; set; }

        [StringLength(500)]
        [Display(Name = "Şikayet / Ön Not (İsteğe Bağlı)")]
        public string? SikayetNotu { get; set; }

        public List<SelectListItem> EvcilHayvanlar { get; set; } = new();
        public List<SelectListItem> Hizmetler { get; set; } = new();
        public List<SelectListItem> Veterinerler { get; set; } = new();
        public List<string> UygunSaatler { get; set; } = new();
    }
}
