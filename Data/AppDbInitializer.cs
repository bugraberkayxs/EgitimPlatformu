using EgitimPlatformu.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration; // IConfiguration için
using System.Threading.Tasks; // Task için

namespace EgitimPlatformu.Data
{
    public static class AppDbInitializer
    {
        public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roleNames = { "Admin", "Ogretmen", "Ogrenci" };

            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }

        public static async Task SeedAdminUserAsync(UserManager<User> userManager, RoleManager<IdentityRole> roleManager, IConfiguration configuration)
        {
            // Admin rolünün var olduğundan emin ol
            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                await roleManager.CreateAsync(new IdentityRole("Admin"));
            }

            // appsettings.json veya User Secrets'tan admin bilgilerini oku
            var adminEmail = configuration["AppSettings:AdminUser:Email"] ?? "admin@egitimplatformu.com";
            var adminPassword = configuration["AppSettings:AdminUser:Password"] ?? "Admin123!"; // Güçlü bir şifre seçin ve User Secrets'ta saklayın!
            var adminFirstName = configuration["AppSettings:AdminUser:FirstName"] ?? "Admin";
            var adminLastName = configuration["AppSettings:AdminUser:LastName"] ?? "User";


            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                User adminUser = new User
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = adminFirstName,
                    LastName = adminLastName,
                    EmailConfirmed = true, // E-posta onayı gerekiyorsa true
                    RegistrationDate = DateTime.UtcNow
                };

                IdentityResult result = await userManager.CreateAsync(adminUser, adminPassword);

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
                // else: Kullanıcı oluşturma veya role ekleme başarısız oldu, loglama yapılabilir.
            }
        }
    }
}