using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class PersonalDataModel(UserManager<ApplicationUser> userManager) : PageModel
    {
        private static readonly JsonSerializerOptions JsonAyar = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            return Page();
        }

        // Oturumdaki kullanıcının temel hesap verilerini JSON dosyası olarak indirir.
        public async Task<IActionResult> OnPostDownloadAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            var roller = await userManager.GetRolesAsync(user);
            var veriler = new
            {
                KullaniciId = user.Id,
                Ad = user.Ad,
                Soyad = user.Soyad,
                Eposta = user.Email,
                Telefon = user.PhoneNumber,
                Roller = roller
            };

            var bytes = JsonSerializer.SerializeToUtf8Bytes(veriler, JsonAyar);
            return File(bytes, "application/json", "SakaVet_KisiselVerilerim.json");
        }
    }
}
