using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Models
{
    public class EvcilHayvanFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Hayvan Sahibi")]
        public string? SahipId { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        [Range(0.05, 500, ErrorMessage = "Kilo 0,05 ile 500 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal? Kilo { get; set; }

        [Display(Name = "Fotoğraf (JPG, PNG, WEBP - En fazla 5 MB)")]
        public IFormFile? Fotograf { get; set; }

        public string? MevcutFotografYolu { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool FotografSil { get; set; }

        public List<SelectListItem> Uyeler { get; set; } = new();
    }
}
