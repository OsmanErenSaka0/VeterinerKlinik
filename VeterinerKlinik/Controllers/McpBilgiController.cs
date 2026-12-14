using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class McpBilgiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IMcpTokenService tokenService) : Controller
    {
        // Giriş yapan kullanıcıya kişisel MCP Bearer anahtarını ve canlı test panelini gösterir.
        public async Task<IActionResult> Index()
        {
            var userId = userManager.GetUserId(User) ?? string.Empty;
            var isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

            var token = tokenService.CreateToken(userId);
            var mcpUrl = $"{Request.Scheme}://{Request.Host}/mcp";

            var ilkVetHizmet = await context.VeterinerHizmetler
                .AsNoTracking()
                .Where(vh => vh.Veteriner!.AktifMi && vh.Hizmet!.AktifMi)
                .OrderBy(vh => vh.VeterinerId)
                .ThenBy(vh => vh.HizmetId)
                .Select(vh => new { vh.VeterinerId, vh.HizmetId })
                .FirstOrDefaultAsync();

            var hayvanSorgu = context.EvcilHayvanlar.AsNoTracking().AsQueryable();
            if (!isStaff)
            {
                hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == userId);
            }

            var varsayilanHayvanId = await hayvanSorgu
                .OrderBy(e => e.Id)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync() ?? 1;

            ViewBag.McpUrl = mcpUrl;
            ViewBag.BearerToken = token;
            ViewBag.VarsayilanVeterinerId = ilkVetHizmet?.VeterinerId ?? 1;
            ViewBag.VarsayilanHizmetId = ilkVetHizmet?.HizmetId ?? 1;
            ViewBag.VarsayilanEvcilHayvanId = varsayilanHayvanId;
            return View();
        }
    }
}
