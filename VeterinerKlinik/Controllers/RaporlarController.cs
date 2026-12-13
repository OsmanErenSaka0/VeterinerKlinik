using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public class RaporlarController(ApplicationDbContext context) : Controller
    {
        // /api/raporlar/ozet REST API ucunu filtrelerle canlı tüketen rapor ekranını hazırlar.
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole(AppRoles.Admin))
            {
                ViewBag.Veterinerler = await context.Veterinerler
                    .AsNoTracking()
                    .Include(v => v.User)
                    .OrderBy(v => v.User!.Ad)
                    .ThenBy(v => v.User!.Soyad)
                    .Select(v => new SelectListItem
                    {
                        Value = v.Id.ToString(),
                        Text = $"Dr. {v.User!.Ad} {v.User.Soyad}"
                    })
                    .ToListAsync();
            }

            ViewBag.Hizmetler = await context.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = h.Ad
                })
                .ToListAsync();

            return View();
        }
    }
}
