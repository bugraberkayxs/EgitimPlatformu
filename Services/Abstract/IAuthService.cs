using EgitimPlatformu.Models.ViewModels.Account; // RegisterViewModel, LoginViewModel vb. için
using Microsoft.AspNetCore.Identity; // IdentityResult için
using System.Threading.Tasks; // Task için
using EgitimPlatformu.Models.Entities; // User için

namespace EgitimPlatformu.Services.Abstract
{
    public interface IAuthService
    {
        Task<IdentityResult> RegisterUserAsync(RegisterViewModel model);
        Task<SignInResult> LoginUserAsync(LoginViewModel model);
        Task LogoutUserAsync();
        Task<User?> GetCurrentUserAsync(System.Security.Claims.ClaimsPrincipal principal);
        Task<IdentityResult> ChangePasswordAsync(User user, string currentPassword, string newPassword);
        Task<IdentityResult> UpdateProfileAsync(User user, ProfileViewModel model);
        // E-posta onayı, şifre sıfırlama gibi ek metotlar buraya eklenebilir.
        // Task<string> GenerateEmailConfirmationTokenAsync(User user);
        // Task<IdentityResult> ConfirmEmailAsync(User user, string token);
        // Task<string> GeneratePasswordResetTokenAsync(User user);
        // Task<IdentityResult> ResetPasswordAsync(User user, string token, string newPassword);
    }
}