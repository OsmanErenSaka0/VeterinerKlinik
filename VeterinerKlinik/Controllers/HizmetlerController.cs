using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class HizmetlerController(ApplicationDbContext context) : Controller
    {
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var isAdmin = User.IsInRole(AppRoles.Admin);
            var query = context.Hizmetler.AsNoTracking();

            if (!isAdmin)
            {
                query = query.Where(h => h.AktifMi);
            }

            var hizmetler = await query.OrderBy(h => h.Ad).ToListAsync();
            return View(hizmetler);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hizmet = await context.Hizmetler
                .AsNoTracking()
                .Include(h => h.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Veteriner!)
                        .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null || (!hizmet.AktifMi && !User.IsInRole(AppRoles.Admin)))
            {
                return NotFound();
            }

            return View(hizmet);
        }

        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult Create()
        {
            return View(new Hizmet { AktifMi = true, SureDakika = 30 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,AktifMi")] Hizmet model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Ad = model.Ad.Trim();
            model.Aciklama = model.Aciklama?.Trim();

            context.Hizmetler.Add(model);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hizmet başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,AktifMi")] Hizmet model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            hizmet.Ad = model.Ad.Trim();
            hizmet.Aciklama = model.Aciklama?.Trim();
            hizmet.SureDakika = model.SureDakika;
            hizmet.Ucret = model.Ucret;
            hizmet.AktifMi = model.AktifMi;

            await context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Hizmet başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hizmet = await context.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }

            return View(hizmet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            var hasAppointments = await context.Randevular.AnyAsync(r => r.HizmetId == id);
            if (hasAppointments)
            {
                hizmet.AktifMi = false;
                await context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Bu hizmete ait randevular bulunduğu için silinmedi, pasif duruma alındı.";
                return RedirectToAction(nameof(Index));
            }

            context.Hizmetler.Remove(hizmet);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hizmet başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
