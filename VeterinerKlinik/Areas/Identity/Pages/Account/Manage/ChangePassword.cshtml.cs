using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class ChangePasswordModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        [TempData]
        public string? StatusMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Mevcut şifre alanı zorunludur.")]
            [DataType(DataType.Password)]
            [Display(Name = "Mevcut Şifre")]
            public string OldPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Yeni şifre alanı zorunludur.")]
            [StringLength(100, MinimumLength = 3, ErrorMessage = "Yeni şifre en az {2}, en fazla {1} karakter olmalıdır.")]
            [DataType(DataType.Password)]
            [Display(Name = "Yeni Şifre")]
            public string NewPassword { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Yeni Şifre (Tekrar)")]
            [Compare("NewPassword", ErrorMessage = "Yeni şifre ve tekrar alanı eşleşmiyor.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            return Page();
        }

        // Kullanıcının mevcut şifresini doğrulayarak yeni şifresini kaydeder.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            var sonuc = await userManager.ChangePasswordAsync(user, Input.OldPassword, Input.NewPassword);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    var mesaj = hata.Code switch
                    {
                        "PasswordMismatch" => "Mevcut şifreniz hatalı.",
                        "PasswordTooShort" => "Yeni şifre en az 3 karakter olmalıdır.",
                        _ => "Şifre değiştirilirken bir hata oluştu."
                    };
                    ModelState.AddModelError(string.Empty, mesaj);
                }

                return Page();
            }

            await signInManager.RefreshSignInAsync(user);
            StatusMessage = "Şifreniz başarıyla değiştirildi.";
            return RedirectToPage();
        }
    }
}
