using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Account;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims; // ClaimsPrincipal için
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Concrete
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IUserService _userService; // Rol atama gibi işlemler için

        public AuthService(UserManager<User> userManager, SignInManager<User> signInManager, IUserService userService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userService = userService;
        }

        public async Task<IdentityResult> RegisterUserAsync(RegisterViewModel model)
        {
            var user = new User
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                RegistrationDate = DateTime.UtcNow,
                EmailConfirmed = true, // E-posta onayı özelliği eklenirse false yapılabilir
                ProfilePictureUrl = "/images/default_avatar.png" // <<--- YENİ EKLENEN SATIR
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                if (model.SelectedRole != "Ogrenci" && model.SelectedRole != "Ogretmen")
                {
                    return IdentityResult.Failed(new IdentityError { Description = "Geçersiz rol seçimi." });
                }
                // _logger.LogInformation($"Yeni kullanıcı {model.Email} için {model.SelectedRole} rolü atanıyor.");
                var roleAssignResult = await _userService.AddUserToRoleAsync(user, model.SelectedRole);
                if (!roleAssignResult.Succeeded)
                {
                    // _logger.LogError($"Kullanıcı {model.Email} oluşturuldu ancak {model.SelectedRole} rolü atanamadı. Hatalar: {string.Join(", ", roleAssignResult.Errors.Select(e => e.Description))}");
                    // await _userManager.DeleteAsync(user); // Opsiyonel: Rol atanamazsa kullanıcıyı sil
                    return roleAssignResult;
                }
            }
            return result;
        }

        public async Task<SignInResult> LoginUserAsync(LoginViewModel model)
        {
            // Kullanıcıyı kilitleme özelliğini aktif etmek için lockoutOnFailure: true
            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
            return result;
        }

        public async Task LogoutUserAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<User?> GetCurrentUserAsync(ClaimsPrincipal principal)
        {
            if (principal == null)
            {
                return null;
            }
            return await _userManager.GetUserAsync(principal);
        }

        public async Task<IdentityResult> ChangePasswordAsync(User user, string currentPassword, string newPassword)
        {
            return await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        }

        public async Task<IdentityResult> UpdateProfileAsync(User user, ProfileViewModel model)
        {
            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Email = model.Email; // Email değişikliği için ayrı bir onay süreci gerekebilir.
            user.PhoneNumber = model.PhoneNumber;
            // ProfilePictureUrl IFileService ile güncellenmeli ve buraya sadece URL'i set edilmeli.
            // Bu metodun IFileService'i de alması gerekebilir veya Controller'da bu işlem yapılıp User'a set edilebilir.

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded && user.Email != model.Email) // Eğer e-posta değiştiyse
            {
                // Eski e-posta ile ilişkili UserName'i de güncellemek gerekebilir
                // veya e-posta değişikliği için özel bir akış izlenebilir.
                // Şimdilik UserName'i de güncelleyelim.
                var setEmailResult = await _userManager.SetUserNameAsync(user, model.Email);
                if (!setEmailResult.Succeeded) return setEmailResult; // Hata oluşursa döndür

                // E-posta değiştiyse, tekrar Sign In olması gerekebilir.
                // await _signInManager.RefreshSignInAsync(user); // Bu satır kullanıcının oturumunu yeniler.
            }
            return result;
        }

        // Diğer IAuthService metot implementasyonları (Şifre Sıfırlama, E-posta Onayı vb.)
        // public async Task<string> GenerateEmailConfirmationTokenAsync(User user)
        // {
        //     return await _userManager.GenerateEmailConfirmationTokenAsync(user);
        // }

        // public async Task<IdentityResult> ConfirmEmailAsync(User user, string token)
        // {
        //     return await _userManager.ConfirmEmailAsync(user, token);
        // }

        // public async Task<string> GeneratePasswordResetTokenAsync(User user)
        // {
        //     return await _userManager.GeneratePasswordResetTokenAsync(user);
        // }

        // public async Task<IdentityResult> ResetPasswordAsync(User user, string token, string newPassword)
        // {
        //     return await _userManager.ResetPasswordAsync(user, token, newPassword);
        // }
    }
}