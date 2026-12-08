using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class KlinikController(ApplicationDbContext context) : Controller
    {
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var klinik = await context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null)
            {
                return NotFound();
            }

            return View(klinik);
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit()
        {
            var klinik = await context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null)
            {
                return NotFound();
            }

            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (model.KapanisSaati <= model.AcilisSaati)
            {
                ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var klinik = await context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }

            klinik.Ad = model.Ad.Trim();
            klinik.Adres = model.Adres.Trim();
            klinik.Telefon = model.Telefon.Trim();
            klinik.AcilisSaati = model.AcilisSaati;
            klinik.KapanisSaati = model.KapanisSaati;

            await context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Klinik bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
