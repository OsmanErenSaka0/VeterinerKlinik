namespace VeterinerKlinik.Models
{
    public class HizmetCiroItem
    {
        public string HizmetAd { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamTutar { get; set; }
        public int Yuzde { get; set; }
    }

    public class HomeIndexViewModel
    {
        public Klinik? Klinik { get; set; }
        public string KullaniciAdSoyad { get; set; } = string.Empty;

        // Ziyaretçi ana sayfası verileri
        public List<Hizmet> Hizmetler { get; set; } = new();
        public int AktifHizmetSayisi { get; set; }
        public int AktifVeterinerSayisi { get; set; }

        // Üye ana sayfası verileri
        public List<EvcilHayvan> UyeEvcilHayvanlar { get; set; } = new();
        public List<Randevu> UyeRandevular { get; set; } = new();
        public int UyeYaklasanRandevuSayisi { get; set; }

        // Veteriner ana sayfası verileri
        public int? VeterinerId { get; set; }
        public string? VeterinerUzmanlik { get; set; }
        public List<GunMusaitlikItem> VeterinerTakvimi { get; set; } = new();
        public List<Randevu> VeterinerRandevular { get; set; } = new();
        public int VeterinerBugunkuRandevuSayisi { get; set; }
        public int VeterinerBekleyenRandevuSayisi { get; set; }

        // Admin ana sayfası (ciro ve yönetim özeti) verileri
        public decimal ToplamCiro { get; set; }
        public decimal BuAyCiro { get; set; }
        public decimal PlanliCiro { get; set; }
        public int TamamlananRandevuSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }
        public int OnayliRandevuSayisi { get; set; }
        public int ToplamEvcilHayvanSayisi { get; set; }
        public int ToplamUyeSayisi { get; set; }
        public List<HizmetCiroItem> HizmetCiroDagilimi { get; set; } = new();
        public List<Randevu> AdminSonRandevular { get; set; } = new();
    }
}
