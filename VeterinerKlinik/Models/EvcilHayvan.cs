using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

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

        [Range(0.05, 500, ErrorMessage = "Geçerli bir kilo değeri giriniz.")]
        [Column(TypeName = "decimal(5,2)")]
        [Display(Name = "Kilo (kg)")]
        public decimal? Kilo { get; set; }

        [StringLength(260)]
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
