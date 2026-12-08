namespace VeterinerKlinik.Models
{
    public class HomeIndexViewModel
    {
        public Klinik? Klinik { get; set; }
        public List<Hizmet> Hizmetler { get; set; } = new();
        public int AktifVeterinerSayisi { get; set; }
    }
}
