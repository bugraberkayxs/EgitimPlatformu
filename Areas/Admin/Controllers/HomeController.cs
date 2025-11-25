using EgitimPlatformu.Services.Abstract; // ICourseService, IUserService
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using EgitimPlatformu.Models.ViewModels.Admin; // AdminDashboardViewModel (oluşturulacak)
using EgitimPlatformu.Models.ViewModels.Course; // CourseViewModel

namespace EgitimPlatformu.Web.Areas.Admin.Controllers
{
    [Area("Admin")] // Bu Controller'ın "Admin" Area'sına ait olduğunu belirtir
    [Authorize(Roles = "Admin")] // Sadece "Admin" rolündeki kullanıcılar erişebilir
    public class HomeController : Controller
    {
        private readonly ICourseService _courseService;
        private readonly IUserService _userService; // Genel kullanıcı istatistikleri için
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            ICourseService courseService,
            IUserService userService,
            ILogger<HomeController> logger)
        {
            _courseService = courseService;
            _userService = userService;
            _logger = logger;
        }

        // GET: /Admin/Home/Index veya /Admin veya /Admin/Home
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("Admin accessing dashboard (Admin/Home/Index).");

            var allCourses = await _courseService.GetAllCoursesAsync();
            var allUsers = await _userService.GetAllUsersAsync(); // Tüm kullanıcıları al

            var viewModel = new AdminDashboardViewModel
            {
                TotalCourses = allCourses.Count(),
                PublishedCourses = allCourses.Count(c => c.IsPublished),
                PendingApprovalCourses = allCourses.Count(c => !c.IsApproved && c.IsPublished), // Yayınlanmış ama onaylanmamış
                TotalStudents = (await _userService.GetUsersInRoleAsync("Ogrenci")).Count(),
                TotalTeachers = (await _userService.GetUsersInRoleAsync("Ogretmen")).Count(),
                // Son eklenen birkaç kurs veya onay bekleyenler listesi de eklenebilir.
                RecentCourses = allCourses
                                .OrderByDescending(c => c.CreationDate)
                                .Take(5)
                                .Select(c => new CourseViewModel
                                {
                                    Id = c.Id,
                                    Title = c.Title,
                                    IsPublished = c.IsPublished,
                                    IsApproved = c.IsApproved,
                                    TeacherFullName = (c.Teacher != null) ? $"{c.Teacher.FirstName} {c.Teacher.LastName}" : "Bilinmiyor",
                                    CreationDate = c.CreationDate
                                }).ToList(),
                CoursesAwaitingApproval = allCourses
                                .Where(c => !c.IsApproved && c.IsPublished) // Yayınlanmış ama onay bekleyen
                                .OrderByDescending(c => c.CreationDate)
                                .Take(5) // İlk 5 tanesini göster
                                .Select(c => new CourseViewModel
                                {
                                    Id = c.Id,
                                    Title = c.Title,
                                    TeacherFullName = (c.Teacher != null) ? $"{c.Teacher.FirstName} {c.Teacher.LastName}" : "Bilinmiyor",
                                    CreationDate = c.CreationDate
                                }).ToList()
            };

            return View(viewModel);
        }
    }
}