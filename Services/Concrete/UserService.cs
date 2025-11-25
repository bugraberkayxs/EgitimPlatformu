using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore; // ToListAsync için
using System.Collections.Generic;
using System.Linq; // IQueryable işlemleri için
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Concrete
{
    public class UserService : IUserService
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager; // Rolleri yönetmek için

        public UserService(UserManager<User> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<User?> GetUserByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _userManager.FindByEmailAsync(email);
        }

        public async Task<IList<string>> GetUserRolesAsync(User user)
        {
            return await _userManager.GetRolesAsync(user);
        }

        public async Task<IdentityResult> AddUserToRoleAsync(User user, string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                return IdentityResult.Failed(new IdentityError { Description = "Rol adı boş olamaz." });
            }

            // Rolün var olup olmadığını kontrol et
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                // İsteğe bağlı: Rol yoksa oluşturabilir veya hata dönebiliriz.
                // Şimdilik hata dönelim, rollerin AppDbInitializer'da oluşturulduğunu varsayıyoruz.
                return IdentityResult.Failed(new IdentityError { Description = $"'{roleName}' adında bir rol bulunamadı." });
            }

            return await _userManager.AddToRoleAsync(user, roleName);
        }

        public async Task<IdentityResult> RemoveUserFromRoleAsync(User user, string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                return IdentityResult.Failed(new IdentityError { Description = "Rol adı boş olamaz." });
            }
            return await _userManager.RemoveFromRoleAsync(user, roleName);
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            return await _userManager.Users.ToListAsync();
        }

        public async Task<IEnumerable<User>> GetUsersInRoleAsync(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName) || !await _roleManager.RoleExistsAsync(roleName))
            {
                return new List<User>(); // Boş liste veya hata fırlatılabilir
            }
            return await _userManager.GetUsersInRoleAsync(roleName);
        }

        // public async Task<IdentityResult> UpdateUserAsync(User user)
        // {
        //     return await _userManager.UpdateAsync(user);
        // }

        // public async Task<IdentityResult> DeleteUserAsync(User user)
        // {
        //     // Gerçek silme yerine kullanıcıyı pasif hale getirmek (soft delete) daha iyi bir pratik olabilir.
        //     // user.IsActive = false; await _userManager.UpdateAsync(user);
        //     return await _userManager.DeleteAsync(user);
        // }
    }
}