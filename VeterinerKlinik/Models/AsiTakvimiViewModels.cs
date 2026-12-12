using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Models
{
    public static class AsiTakvimHelper
    {
        public static string DurumEtiketi(DateTime? sonrakiDozTarihi)
        {
            if (!sonrakiDozTarihi.HasValue)
            {
                return "Uygulandı";
            }

            var gunFarki = (sonrakiDozTarihi.Value.Date - DateTime.Today).Days;
            if (gunFarki < 0)
            {
                return $"Gecikti ({Math.Abs(gunFarki)} gün)";
            }

            if (gunFarki == 0)
            {
                return "Bugün Sonraki Doz";
            }

            if (gunFarki <= 30)
            {
                return $"Yaklaşıyor ({gunFarki} gün kaldı)";
            }

            return "Planlı";
        }

        public static string RozetSinifi(DateTime? sonrakiDozTarihi)
        {
            if (!sonrakiDozTarihi.HasValue)
            {
                return "bg-success";
            }

            var gunFarki = (sonrakiDozTarihi.Value.Date - DateTime.Today).Days;
            if (gunFarki < 0)
            {
                return "bg-danger";
            }

            if (gunFarki <= 30)
            {
                return "bg-warning text-dark";
            }

            return "bg-info text-dark";
        }
    }

    public class AsiTakvimiIndexViewModel
    {
        public List<AsiKaydi> Kayitlar { get; set; } = new();
        public List<SelectListItem> EvcilHayvanlar { get; set; } = new();
        public int? SeciliEvcilHayvanId { get; set; }
        public string SeciliFiltre { get; set; } = "tumu";
        public int ToplamKayitSayisi { get; set; }
        public int YaklasanSayisi { get; set; }
        public int GecikmisSayisi { get; set; }
    }

    public class AsiKaydiFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime YapildigiTarih { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi (İsteğe Bağlı)")]
        public DateTime? SonrakiDozTarihi { get; set; }

        [StringLength(500)]
        [Display(Name = "Açıklama / Not")]
        public string? Aciklama { get; set; }

        public List<SelectListItem> EvcilHayvanlar { get; set; } = new();
    }
}
