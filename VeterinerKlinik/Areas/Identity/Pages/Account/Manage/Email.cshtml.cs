using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class EmailModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager) : PageModel
    {
        public string MevcutEmail { get; set; } = string.Empty;

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Yeni e-posta adresi zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
            [Display(Name = "Yeni E-posta Adresi")]
            public string YeniEmail { get; set; } = string.Empty;
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            MevcutEmail = await userManager.GetEmailAsync(user) ?? string.Empty;
            Input = new InputModel
            {
                YeniEmail = MevcutEmail
            };
        }

        // Kullanıcının mevcut e-posta adresini ekrana yükler.
        public async Task<IActionResult> OnGetAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            await LoadAsync(user);
            return Page();
        }

        // E-posta ve kullanıcı adını çakışma kontrolü yaparak günceller.
        public async Task<IActionResult> OnPostAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            if (!ModelState.IsValid)
            {
                MevcutEmail = await userManager.GetEmailAsync(user) ?? string.Empty;
                return Page();
            }

            var mevcut = await userManager.GetEmailAsync(user) ?? string.Empty;
            var yeniEmail = Input.YeniEmail.Trim();

            if (string.Equals(yeniEmail, mevcut, StringComparison.OrdinalIgnoreCase))
            {
                StatusMessage = "E-posta adresiniz zaten aynı olduğu için değişiklik yapılmadı.";
                return RedirectToPage();
            }

            var baskaKullanici = await userManager.FindByEmailAsync(yeniEmail);
            if (baskaKullanici != null && baskaKullanici.Id != user.Id)
            {
                ModelState.AddModelError("Input.YeniEmail", "Bu e-posta adresi başka bir kullanıcı tarafından kullanılmaktadır.");
                MevcutEmail = mevcut;
                return Page();
            }

            var emailSonuc = await userManager.SetEmailAsync(user, yeniEmail);
            var userNameSonuc = await userManager.SetUserNameAsync(user, yeniEmail);

            if (!emailSonuc.Succeeded || !userNameSonuc.Succeeded)
            {
                StatusMessage = "Hata: E-posta adresi güncellenirken bir sorun oluştu.";
                return RedirectToPage();
            }

            await signInManager.RefreshSignInAsync(user);
            StatusMessage = "E-posta adresiniz başarıyla güncellendi.";
            return RedirectToPage();
        }
    }
}
