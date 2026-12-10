namespace VeterinerKlinik.Models
{
    public class HomeIndexViewModel
    {
        public Klinik? Klinik { get; set; }
        public List<Hizmet> Hizmetler { get; set; } = new();
        public int AktifHizmetSayisi { get; set; }
        public int AktifVeterinerSayisi { get; set; }
    }
}
