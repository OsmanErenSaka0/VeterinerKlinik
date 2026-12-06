using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres alanı zorunludur.")]
        [StringLength(250)]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Açılış Saati")]
        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);
    }
}
