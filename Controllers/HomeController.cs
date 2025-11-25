using EgitimPlatformu.Models.ViewModels; // ErrorViewModel için (standart gelir)
using EgitimPlatformu.Models.ViewModels.Course; // CourseViewModel için
using EgitimPlatformu.Services.Abstract; // ICourseService için
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics; // Activity için
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization; // [AllowAnonymous] için

namespace EgitimPlatformu.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ICourseService _courseService;

        public HomeController(ILogger<HomeController> logger, ICourseService courseService)
        {
            _logger = logger;
            _courseService = courseService;
        }

        // GET: /Home/Index veya /
        [AllowAnonymous] // Ana sayfa herkes tarafýndan görüntülenebilir
        public async Task<IActionResult> Index(string? searchTerm = null)
        {
            IEnumerable<Models.Entities.Course> courses;
            ViewData["SearchTerm"] = searchTerm;

            if (!string.IsNullOrEmpty(searchTerm))
            {
                _logger.LogInformation("Searching courses with term: {SearchTerm}", searchTerm);
                courses = await _courseService.SearchCoursesAsync(searchTerm);
            }
            else
            {
                _logger.LogInformation("Fetching published courses for home page.");
                courses = await _courseService.GetPublishedCoursesAsync();
            }

            var courseViewModels = courses.Select(c => new CourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description.Length > 100 ? c.Description.Substring(0, 100) + "..." : c.Description, // Kýsa açýklama
                Price = c.Price,
                CoverImageUrl = c.CoverImageUrl ?? "/images/default_course_cover.png", // Varsayýlan kapak resmi
                TeacherFullName = (c.Teacher != null) ? $"{c.Teacher.FirstName} {c.Teacher.LastName}" : "Bilinmiyor",
                TeacherProfilePictureUrl = c.Teacher?.ProfilePictureUrl,
                CreationDate = c.CreationDate,
                LastUpdatedDate = c.LastUpdatedDate,
                EnrolledStudentCount = c.Enrollments?.Count ?? 0 // Null check eklendi
            }).ToList();

            return View(courseViewModels);
        }

        // GET: /Home/Privacy
        [AllowAnonymous]
        public IActionResult Privacy()
        {
            _logger.LogInformation("Privacy page accessed.");
            return View();
        }

        // GET: /Home/About
        [AllowAnonymous]
        public IActionResult About()
        {
            _logger.LogInformation("About page accessed.");
            // Ýsteðe baðlý olarak About sayfasý için bir ViewModel oluþturulabilir.
            return View();
        }

        // GET: /Home/Contact
        [AllowAnonymous]
        public IActionResult Contact()
        {
            _logger.LogInformation("Contact page accessed.");
            // Ýsteðe baðlý olarak Contact sayfasý için bir ViewModel (örneðin iletiþim formu için) oluþturulabilir.
            return View();
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [AllowAnonymous]
        public IActionResult Error()
        {
            var errorViewModel = new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier };
            _logger.LogError("Error page accessed. RequestId: {RequestId}", errorViewModel.RequestId);
            return View(errorViewModel);
        }
    }
}