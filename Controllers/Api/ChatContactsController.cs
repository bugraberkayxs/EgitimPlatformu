// Dosya Yolu: Controllers/Api/ChatContactsController.cs
using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Controllers.Api // Root namespace'inize göre burası EgitimPlatformu.Web.Controllers.Api de olabilir
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatContactsController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly AppDbContext _context;
        private readonly ILogger<ChatContactsController> _logger;

        public ChatContactsController(UserManager<User> userManager, AppDbContext context, ILogger<ChatContactsController> logger)
        {
            _userManager = userManager;
            _context = context;
            _logger = logger;
        }

        [HttpGet("allrelevant")]
        public async Task<IActionResult> GetAllRelevantContacts()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                _logger.LogWarning("GetAllRelevantContacts: Current user not found. User claims principal: {UserIdentityName}", User?.Identity?.Name);
                return Unauthorized(new { message = "Kullanıcı bulunamadı veya yetkisiz." });
            }

            var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
            _logger.LogInformation("User {UserId} (Roles: {UserRoles}) requested all relevant contacts.", currentUser.Id, string.Join(",", currentUserRoles));

            List<object> contacts = new List<object>();
            var currentUserId = currentUser.Id;

            if (await _userManager.IsInRoleAsync(currentUser, "Ogrenci"))
            {
                _logger.LogInformation("User {UserId} is Ogrenci. Fetching teachers.", currentUserId);
                var teachers = await _userManager.GetUsersInRoleAsync("Ogretmen");
                _logger.LogInformation("Found {TeacherCount} users with 'Ogretmen' role.", teachers.Count);
                contacts.AddRange(teachers
                    .Where(t => t.Id != currentUserId)
                    .Select(t => new
                    {
                        userId = t.Id,
                        fullName = $"{t.FirstName} {t.LastName}".Trim(),
                        profilePictureUrl = t.ProfilePictureUrl ?? "/images/default_avatar.png",
                        role = "Ogretmen"
                    }));
            }
            else if (await _userManager.IsInRoleAsync(currentUser, "Ogretmen"))
            {
                _logger.LogInformation("User {UserId} is Ogretmen. Fetching related students and other contacts.", currentUserId);

                var enrolledStudentIds = await _context.Courses
                    .Where(c => c.TeacherId == currentUserId)
                    .SelectMany(c => c.Enrollments)
                    .Select(e => e.StudentId)
                    .Distinct()
                    .ToListAsync();
                _logger.LogInformation("Found {Count} distinct enrolled student IDs for teacher {TeacherId}: [{StudentIds}]", enrolledStudentIds.Count, currentUserId, string.Join(",", enrolledStudentIds));

                var messagedUserIds = await _context.Messages
                    .Where(m => m.ReceiverId == currentUserId || m.SenderId == currentUserId)
                    .Select(m => m.SenderId == currentUserId ? m.ReceiverId : m.SenderId)
                    .Distinct()
                    .ToListAsync();
                _logger.LogInformation("Found {Count} distinct messaged user IDs for teacher {TeacherId}: [{MessagedIds}]", messagedUserIds.Count, currentUserId, string.Join(",", messagedUserIds));

                var relevantUserIds = enrolledStudentIds.Union(messagedUserIds).Distinct().Where(id => id != currentUserId).ToList();
                _logger.LogInformation("Total {Count} unique relevant user IDs (excluding self) for teacher {TeacherId}: [{RelevantIds}]", relevantUserIds.Count, currentUserId, string.Join(",", relevantUserIds));

                if (relevantUserIds.Any())
                {
                    var relevantUsers = await _userManager.Users
                                            .Where(u => relevantUserIds.Contains(u.Id))
                                            .ToListAsync();

                    _logger.LogInformation("Fetched {Count} user details for relevant IDs.", relevantUsers.Count);

                    foreach (var user in relevantUsers)
                    {
                        var roles = await _userManager.GetRolesAsync(user);
                        contacts.Add(new
                        {
                            userId = user.Id,
                            fullName = $"{user.FirstName} {user.LastName}".Trim(),
                            profilePictureUrl = user.ProfilePictureUrl ?? "/images/default_avatar.png",
                            role = roles.FirstOrDefault() ?? "Bilinmiyor"
                        });
                    }
                }
            }
            else if (await _userManager.IsInRoleAsync(currentUser, "Admin"))
            {
                _logger.LogInformation("User {UserId} is Admin. Fetching all Ogretmen and Ogrenci.", currentUserId);
                var allTeachers = await _userManager.GetUsersInRoleAsync("Ogretmen");
                var allStudents = await _userManager.GetUsersInRoleAsync("Ogrenci");

                contacts.AddRange(allTeachers
                   .Where(t => t.Id != currentUserId)
                   .Select(t => new { userId = t.Id, fullName = $"{t.FirstName} {t.LastName}".Trim(), profilePictureUrl = t.ProfilePictureUrl ?? "/images/default_avatar.png", role = "Ogretmen" }));

                contacts.AddRange(allStudents
                   .Where(s => s.Id != currentUserId)
                   .Select(s => new { userId = s.Id, fullName = $"{s.FirstName} {s.LastName}".Trim(), profilePictureUrl = s.ProfilePictureUrl ?? "/images/default_avatar.png", role = "Ogrenci" }));
            }


            var uniqueContacts = contacts
                .GroupBy(c => ((dynamic)c).userId)
                .Select(g => g.First())
                .ToList();

            _logger.LogInformation("Returning {Count} unique contacts for user {UserId}.", uniqueContacts.Count, currentUserId);
            return Ok(uniqueContacts);
        }
    }
}