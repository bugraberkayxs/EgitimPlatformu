using EgitimPlatformu.Models.Entities;
using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Abstract
{
    public interface IUserService
    {
        Task<User?> GetUserByIdAsync(string userId);
        Task<User?> GetUserByEmailAsync(string email);
        Task<IList<string>> GetUserRolesAsync(User user);
        Task<IdentityResult> AddUserToRoleAsync(User user, string roleName);
        Task<IdentityResult> RemoveUserFromRoleAsync(User user, string roleName);
        Task<IEnumerable<User>> GetAllUsersAsync(); // Admin için
        Task<IEnumerable<User>> GetUsersInRoleAsync(string roleName); // Belirli roldeki kullanıcıları listelemek için
        // Kullanıcı güncelleme, silme (dikkatli olunmalı) gibi metotlar eklenebilir.
        // Task<IdentityResult> UpdateUserAsync(User user);
        // Task<IdentityResult> DeleteUserAsync(User user); // Genellikle soft delete tercih edilir.
    }
}