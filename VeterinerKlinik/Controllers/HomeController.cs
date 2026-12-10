using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class HomeController(ApplicationDbContext context) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeIndexViewModel
            {
                Klinik = await context.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
                Hizmetler = await context.Hizmetler
                    .AsNoTracking()
                    .Where(h => h.AktifMi)
                    .OrderBy(h => h.Ad)
                    .Take(6)
                    .ToListAsync(),
                AktifHizmetSayisi = await context.Hizmetler.CountAsync(h => h.AktifMi),
                AktifVeterinerSayisi = await context.Veterinerler.CountAsync(v => v.AktifMi)
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
