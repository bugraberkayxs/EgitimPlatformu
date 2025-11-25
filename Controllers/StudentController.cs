using EgitimPlatformu.Models.ViewModels.Course; // CourseViewModel için
using EgitimPlatformu.Models.ViewModels.Student; // MyCoursesViewModel için
using EgitimPlatformu.Services.Abstract; // ICourseService için
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using EgitimPlatformu.Models.Entities; // User için

namespace EgitimPlatformu.Controllers
{
    [Authorize(Roles = "Ogrenci,Admin")] // Öğrenciler ve Adminler erişebilir
    public class StudentController : Controller
    {
        private readonly ICourseService _courseService;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<StudentController> _logger;

        public StudentController(
            ICourseService courseService,
            UserManager<User> userManager,
            ILogger<StudentController> logger)
        {
            _courseService = courseService;
            _userManager = userManager;
            _logger = logger;
        }
        [HttpGet]
        public IActionResult Chat()
        {
            _logger.LogInformation("Teacher (or Admin acting as Teacher) navigating to Chat page.");
            return View("../Student/Chat"); // Öğrenci için olan Chat.cshtml'i kullanıyoruz
        }
        // GET: /Student/MyCourses
        public async Task<IActionResult> MyCourses()
        {
            _logger.LogInformation("Student/Admin accessing MyCourses page.");
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                _logger.LogWarning("MyCourses: Current user not found, though authorized.");
                return Challenge(); // Kullanıcı bulunamazsa veya yetkisizse
            }

            // Admin bu sayfaya gelirse ve belirli bir öğrencinin kurslarını görmek isterse
            // buraya bir 'studentId' parametresi eklenebilir. Şimdilik sadece giriş yapan kullanıcının kursları.
            var enrolledCoursesEntities = await _courseService.GetEnrolledCoursesByStudentAsync(currentUser.Id);

            var courseViewModels = enrolledCoursesEntities.Select(c => new CourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description.Length > 100 ? c.Description.Substring(0, 100) + "..." : c.Description,
                CoverImageUrl = c.CoverImageUrl ?? "/images/default_course_cover.png",
                TeacherFullName = (c.Teacher != null) ? $"{c.Teacher.FirstName} {c.Teacher.LastName}" : "Bilinmiyor",
                // İlerleme durumu gibi ek bilgiler de eklenebilir
            }).ToList();

            var model = new MyCoursesViewModel
            {
                EnrolledCourses = courseViewModels
            };

            _logger.LogInformation("User {UserId} fetched {Count} enrolled courses.", currentUser.Id, courseViewModels.Count);
            return View(model);
        }

        // GET: /Student/Chat
        // SignalR sohbet arayüzü için bir action (view'ı daha sonra doldurulacak)
        

        // Diğer öğrenciye özel sayfalar buraya eklenebilir:
        // Örneğin:
        // public async Task<IActionResult> MyProfile() { ... } // AccountController'daki Profile'dan farklı olarak öğrenciye özel bilgiler
        // public async Task<IActionResult> MyCertificates() { ... }
    }
}