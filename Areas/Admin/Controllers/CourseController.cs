using EgitimPlatformu.Models.ViewModels;
using EgitimPlatformu.Models.ViewModels.Course;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CourseController : Controller
    {
        private readonly ICourseService _courseService;
        private readonly ILogger<CourseController> _logger;

        public CourseController(ICourseService courseService, ILogger<CourseController> logger)
        {
            _courseService = courseService;
            _logger = logger;
        }

        // GET: /Admin/Course veya /Admin/Course/Index
        public async Task<IActionResult> Index(string? statusFilter = null, string? searchTerm = null)
        {
            _logger.LogInformation("Admin listing courses with status filter: '{StatusFilter}' and search term: '{SearchTerm}'", statusFilter, searchTerm);
            ViewData["CurrentFilter"] = statusFilter;
            ViewData["SearchTerm"] = searchTerm;

            var courses = await _courseService.GetAllCoursesAsync(); // Tüm kursları al

            if (!string.IsNullOrEmpty(searchTerm))
            {
                var lowerSearchTerm = searchTerm.ToLower();
                courses = courses.Where(c => c.Title.ToLower().Contains(lowerSearchTerm) ||
                                             (c.Teacher != null && (c.Teacher.FirstName + " " + c.Teacher.LastName).ToLower().Contains(lowerSearchTerm)));
            }

            if (!string.IsNullOrEmpty(statusFilter))
            {
                switch (statusFilter.ToLower())
                {
                    case "published":
                        courses = courses.Where(c => c.IsPublished && c.IsApproved);
                        break;
                    case "unpublished":
                        courses = courses.Where(c => !c.IsPublished && c.IsApproved); // Onaylanmış ama yayında değil
                        break;
                    case "pending":
                        courses = courses.Where(c => !c.IsApproved && c.IsPublished); // Yayınlanmış ama onay bekliyor
                        break;
                    case "notapproved":
                        courses = courses.Where(c => !c.IsApproved); // Hiç onaylanmamış (yayında olsun olmasın)
                        break;
                }
            }

            var courseViewModels = courses.Select(c => new CourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Price = c.Price,
                TeacherFullName = (c.Teacher != null) ? $"{c.Teacher.FirstName} {c.Teacher.LastName}" : "Bilinmiyor",
                CreationDate = c.CreationDate,
                IsPublished = c.IsPublished,
                IsApproved = c.IsApproved,
                EnrolledStudentCount = c.Enrollments?.Count ?? 0
            }).OrderByDescending(c => c.CreationDate).ToList();

            return View(courseViewModels);
        }

        // GET: /Admin/Course/Details/{id}
        public async Task<IActionResult> Details(int id)
        {
            _logger.LogInformation("Admin viewing details for course ID: {CourseId}", id);
            var course = await _courseService.GetCourseWithVideosByIdAsync(id); // Videoları ve yorumları da çekebiliriz
            if (course == null)
            {
                _logger.LogWarning("Admin: Course with ID {CourseId} not found for details view.", id);
                return NotFound("Kurs bulunamadı.");
            }

            var courseViewModel = new CourseViewModel
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,
                Price = course.Price,
                CoverImageUrl = course.CoverImageUrl ?? "/images/default_course_cover.png",
                TeacherId = course.TeacherId,
                TeacherFullName = (course.Teacher != null) ? $"{course.Teacher.FirstName} {course.Teacher.LastName}" : "Bilinmiyor",
                CreationDate = course.CreationDate,
                LastUpdatedDate = course.LastUpdatedDate,
                IsPublished = course.IsPublished,
                IsApproved = course.IsApproved,
                EnrolledStudentCount = course.Enrollments?.Count ?? 0,
                Videos = course.CourseVideos.Select(v => new CourseVideoViewModel
                {
                    Id = v.Id,
                    Title = v.Title,
                    Order = v.Order,
                    DurationString = v.Duration.ToString(@"hh\:mm\:ss")
                }).OrderBy(v => v.Order).ToList(),
                Comments = course.Comments.Select(c => new CommentViewModel
                {
                    Id = c.Id,
                    Text = c.Text,
                    UserFullName = (c.User != null) ? $"{c.User.FirstName} {c.User.LastName}" : "Bilinmeyen Kullanıcı",
                    CommentDate = c.CommentDate
                }).OrderByDescending(cd => cd.CommentDate).ToList()
            };
            return View(courseViewModel);
        }

        // POST: /Admin/Course/ApproveCourse/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCourse(int id)
        {
            _logger.LogInformation("Admin attempting to approve course ID: {CourseId}", id);
            var result = await _courseService.ApproveCourseAsync(id);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Kurs başarıyla onaylandı.";
                _logger.LogInformation("Course ID: {CourseId} approved successfully by admin.", id);
            }
            else
            {
                TempData["ErrorMessage"] = "Kurs onaylanırken bir hata oluştu: " + (result.Errors.Any() ? result.Errors.First().Description : "");
                _logger.LogError("Failed to approve course ID: {CourseId}. Errors: {Errors}", id, string.Join(", ", result.Errors.Select(e => e.Description)));
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Course/TogglePublishStatus/{id}
        // Bu action hem yayınlama hem yayından kaldırma işlevi görebilir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublishStatus(int id)
        {
            _logger.LogInformation("Admin attempting to toggle publish status for course ID: {CourseId}", id);
            var course = await _courseService.GetCourseByIdAsync(id);
            if (course == null)
            {
                _logger.LogWarning("TogglePublishStatus: Course ID {CourseId} not found.", id);
                TempData["ErrorMessage"] = "Kurs bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            Microsoft.AspNetCore.Identity.IdentityResult result;
            if (course.IsPublished)
            {
                result = await _courseService.UnpublishCourseAsync(id);
                if (result.Succeeded) TempData["SuccessMessage"] = "Kurs başarıyla yayından kaldırıldı.";
                else TempData["ErrorMessage"] = "Kurs yayından kaldırılırken bir hata oluştu: " + (result.Errors.Any() ? result.Errors.First().Description : "");
            }
            else
            {
                if (!course.IsApproved) // Onaylanmamış kurs yayınlanamaz
                {
                    TempData["ErrorMessage"] = "Bu kurs henüz onaylanmamış. Yayınlamak için önce onaylayın.";
                    return RedirectToAction(nameof(Index));
                }
                result = await _courseService.PublishCourseAsync(id);
                if (result.Succeeded) TempData["SuccessMessage"] = "Kurs başarıyla yayınlandı.";
                else TempData["ErrorMessage"] = "Kurs yayınlanırken bir hata oluştu: " + (result.Errors.Any() ? result.Errors.First().Description : "");
            }
            if (!result.Succeeded) _logger.LogError("Failed to toggle publish status for course ID: {CourseId}. Errors: {Errors}", id, string.Join(", ", result.Errors.Select(e => e.Description)));

            return RedirectToAction(nameof(Index));
        }


        // GET: /Admin/Course/Edit/{id}
        // Admin için kurs düzenleme (TeacherController'daki EditCourse'a yönlendirebilir veya kendi view'ı olabilir)
        // Şimdilik TeacherController'a yönlendirme daha mantıklı, çünkü aynı işlevsellik.
        // Ancak, adminin öğretmeninkinden farklı alanları düzenleyebilmesi isteniyorsa ayrı bir action ve view gerekir.
        public IActionResult Edit(int id)
        {
            _logger.LogInformation("Admin redirecting to Teacher/EditCourse for course ID: {CourseId}", id);
            // TeacherController'ın Area'sı olmadığı için doğrudan yönlendirme yapabiliriz.
            return RedirectToAction("EditCourse", "Teacher", new { id = id, area = "" });
        }

        // GET: /Admin/Course/Delete/{id}
        // Admin için kurs silme (TeacherController'daki DeleteCourse'a yönlendirebilir)
        public IActionResult Delete(int id)
        {
            _logger.LogInformation("Admin redirecting to Teacher/DeleteCourse for course ID: {CourseId}", id);
            return RedirectToAction("DeleteCourse", "Teacher", new { id = id, area = "" });
        }

        // Admin'in videoları yönetmesi için de TeacherController'daki ManageCourseVideos'a yönlendirebiliriz.
        // GET: /Admin/Course/ManageVideos/{courseId}
        public IActionResult ManageVideos(int courseId)
        {
            _logger.LogInformation("Admin redirecting to Teacher/ManageCourseVideos for course ID: {CourseId}", courseId);
            return RedirectToAction("ManageCourseVideos", "Teacher", new { courseId = courseId, area = "" });
        }

    }
}