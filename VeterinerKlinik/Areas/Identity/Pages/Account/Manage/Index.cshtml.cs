using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class IndexModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager) : PageModel
    {
        public string KullaniciAdi { get; set; } = string.Empty;

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Ad alanı zorunludur.")]
            [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
            [Display(Name = "Ad")]
            public string Ad { get; set; } = string.Empty;

            [Required(ErrorMessage = "Soyad alanı zorunludur.")]
            [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
            [Display(Name = "Soyad")]
            public string Soyad { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
            [Display(Name = "Telefon Numarası")]
            public string? PhoneNumber { get; set; }
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            KullaniciAdi = await userManager.GetUserNameAsync(user) ?? string.Empty;
            var telefon = await userManager.GetPhoneNumberAsync(user);

            Input = new InputModel
            {
                Ad = user.Ad,
                Soyad = user.Soyad,
                PhoneNumber = telefon
            };
        }

        // Giriş yapan kullanıcının profil bilgilerini forma yükler.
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

        // Ad, soyad ve telefon numarası güncellemelerini kaydeder.
        public async Task<IActionResult> OnPostAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bilgisi bulunamadı.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAsync(user);
                return Page();
            }

            var yeniAd = Input.Ad.Trim();
            var yeniSoyad = Input.Soyad.Trim();
            var degisti = false;

            if (user.Ad != yeniAd || user.Soyad != yeniSoyad)
            {
                user.Ad = yeniAd;
                user.Soyad = yeniSoyad;
                degisti = true;
            }

            var mevcutTelefon = await userManager.GetPhoneNumberAsync(user);
            var yeniTelefon = string.IsNullOrWhiteSpace(Input.PhoneNumber) ? null : Input.PhoneNumber.Trim();
            if (yeniTelefon != mevcutTelefon)
            {
                var telefonSonuc = await userManager.SetPhoneNumberAsync(user, yeniTelefon);
                if (!telefonSonuc.Succeeded)
                {
                    StatusMessage = "Hata: Telefon numarası güncellenirken bir sorun oluştu.";
                    return RedirectToPage();
                }
            }

            if (degisti)
            {
                var guncelleSonuc = await userManager.UpdateAsync(user);
                if (!guncelleSonuc.Succeeded)
                {
                    StatusMessage = "Hata: Profil bilgileri kaydedilirken bir sorun oluştu.";
                    return RedirectToPage();
                }
            }

            await signInManager.RefreshSignInAsync(user);
            StatusMessage = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToPage();
        }
    }
}
