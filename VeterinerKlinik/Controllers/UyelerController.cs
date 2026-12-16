using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public class UyelerController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager) : Controller
    {
        // Kayıtlı tüm üyeleri ve her üyenin sahip olduğu evcil hayvanları gruplu olarak listeler.
        public async Task<IActionResult> Index(string? arama)
        {
            var uyeKullanicilar = await userManager.GetUsersInRoleAsync(AppRoles.Uye);
            var uyeIdler = uyeKullanicilar.Select(u => u.Id).ToList();

            var query = context.Users
                .AsNoTracking()
                .AsSplitQuery()
                .Where(u => uyeIdler.Contains(u.Id))
                .Include(u => u.EvcilHayvanlar.OrderBy(e => e.Ad))
                    .ThenInclude(e => e.AsiKayitlari)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var term = arama.Trim();
                query = query.Where(u =>
                    u.Ad.Contains(term) ||
                    u.Soyad.Contains(term) ||
                    (u.Email != null && u.Email.Contains(term)) ||
                    (u.PhoneNumber != null && u.PhoneNumber.Contains(term)) ||
                    u.EvcilHayvanlar.Any(e =>
                        e.Ad.Contains(term) ||
                        e.Tur.Contains(term) ||
                        (e.Irk != null && e.Irk.Contains(term))));
            }

            ViewBag.Arama = arama;
            var uyeler = await query
                .OrderBy(u => u.Ad)
                .ThenBy(u => u.Soyad)
                .ToListAsync();

            return View(uyeler);
        }
    }
}
