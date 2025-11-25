using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Course;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Controllers
{
    [Authorize(Roles = "Ogretmen,Admin")]
    public class TeacherController : Controller
    {
        private readonly ICourseService _courseService;
        private readonly UserManager<User> _userManager;
        private readonly IFileService _fileService;
        private readonly ILogger<TeacherController> _logger;
        private readonly AppDbContext _context;

        public TeacherController(
            ICourseService courseService,
            UserManager<User> userManager,
            IFileService fileService,
            ILogger<TeacherController> logger,
            AppDbContext context)
        {
            _courseService = courseService;
            _userManager = userManager;
            _fileService = fileService;
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            _logger.LogInformation("Teacher/Admin accessing dashboard.");
            var currentUserId = _userManager.GetUserId(User);
            if (currentUserId == null) return Challenge();

            IEnumerable<Course> courses;
            if (User.IsInRole("Admin"))
            {
                courses = await _courseService.GetAllCoursesAsync();
            }
            else
            {
                courses = await _courseService.GetCoursesByTeacherAsync(currentUserId);
            }

            var courseViewModels = courses.Select(c => new CourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Price = c.Price,
                IsPublished = c.IsPublished,
                IsApproved = c.IsApproved,
                CreationDate = c.CreationDate,
                LastUpdatedDate = c.LastUpdatedDate,
                EnrolledStudentCount = c.Enrollments?.Count ?? 0,
                CoverImageUrl = c.CoverImageUrl ?? "/images/default_course_cover.png",
                TeacherFullName = (c.Teacher != null) ? $"{c.Teacher.FirstName} {c.Teacher.LastName}".Trim() : "Bilinmiyor"
            }).OrderByDescending(c => c.CreationDate).ToList();

            return View(courseViewModels);
        }

        public IActionResult CreateCourse()
        {
            _logger.LogInformation("Navigating to Create Course page.");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(CreateCourseViewModel model)
        {
            _logger.LogInformation("Attempting to create a new course with title: {CourseTitle}", model.Title);
            var currentUserId = _userManager.GetUserId(User);
            if (currentUserId == null) return Challenge();

            if (ModelState.IsValid)
            {
                var result = await _courseService.CreateCourseAsync(model, currentUserId);
                if (result.Succeeded)
                {
                    _logger.LogInformation("Course '{CourseTitle}' created successfully by user {UserId}.", model.Title, currentUserId);
                    TempData["SuccessMessage"] = $"'{model.Title}' adlı kurs başarıyla oluşturuldu. Şimdi videolarını ekleyebilirsiniz.";
                    var createdCourse = await _context.Courses
                                                .OrderByDescending(c => c.Id)
                                                .FirstOrDefaultAsync(c => c.Title == model.Title &&
                                                                          c.TeacherId == currentUserId &&
                                                                          c.Description == model.Description &&
                                                                          c.Price == model.Price);
                    if (createdCourse != null)
                    {
                        return RedirectToAction(nameof(ManageCourseVideos), new { courseId = createdCourse.Id });
                    }
                    _logger.LogWarning("Could not reliably find the newly created course '{CourseTitle}'. Redirecting to dashboard.", model.Title);
                    return RedirectToAction(nameof(Dashboard));
                }
                AddErrors(result);
            }
            _logger.LogWarning("Failed to create course '{CourseTitle}'. Model state is invalid.", model.Title);
            return View(model);
        }

        public async Task<IActionResult> EditCourse(int id)
        {
            var course = await _courseService.GetCourseByIdAsync(id);
            if (course == null) { _logger.LogWarning("EditCourse GET: Course ID {CourseId} not found.", id); return NotFound("Kurs bulunamadı."); }
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId)
            {
                _logger.LogWarning("User {UserId} attempted to edit course {CourseId} without authorization.", currentUserId, id);
                return Forbid("Bu kursu düzenleme yetkiniz yok.");
            }
            var model = new EditCourseViewModel
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,
                Price = course.Price,
                ExistingCoverImageUrl = course.CoverImageUrl,
                IsPublished = course.IsPublished
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(int id, EditCourseViewModel model)
        {
            if (id != model.Id) { _logger.LogWarning("EditCourse POST: Route ID {RouteId} does not match model ID {ModelId}.", id, model.Id); return BadRequest("Geçersiz istek."); }
            var courseToCheck = await _courseService.GetCourseByIdAsync(id);
            if (courseToCheck == null) { _logger.LogWarning("EditCourse POST: Course ID {CourseId} not found.", id); return NotFound("Kurs bulunamadı."); }
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && courseToCheck.TeacherId != currentUserId) { _logger.LogWarning("User {UserId} attempted to edit course {CourseId} (POST) without authorization.", currentUserId, id); return Forbid("Bu kursu düzenleme yetkiniz yok."); }

            if (ModelState.IsValid)
            {
                var result = await _courseService.UpdateCourseAsync(model);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = $"'{model.Title}' adlı kurs başarıyla güncellendi.";
                    return RedirectToAction(nameof(Dashboard));
                }
                AddErrors(result);
            }
            _logger.LogWarning("EditCourse POST: Failed to update course ID {CourseId}. ModelState invalid.", id);
            model.ExistingCoverImageUrl = courseToCheck.CoverImageUrl;
            return View(model);
        }

        public async Task<IActionResult> DeleteCourse(int id)
        {
            var course = await _courseService.GetCourseByIdAsync(id);
            if (course == null) return NotFound("Kurs bulunamadı.");
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId) return Forbid("Bu kursu silme yetkiniz yok.");
            return View(new CourseViewModel { Id = course.Id, Title = course.Title });
        }

        [HttpPost, ActionName("DeleteCourse")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourseConfirmed(int id)
        {
            var courseWithEnrollments = await _context.Courses.Include(c => c.Enrollments).FirstOrDefaultAsync(c => c.Id == id);
            if (courseWithEnrollments == null) return NotFound("Silinecek kurs bulunamadı.");
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && courseWithEnrollments.TeacherId != currentUserId) return Forbid("Bu kursu silme yetkiniz yok.");

            if (courseWithEnrollments.Enrollments.Any() && !User.IsInRole("Admin"))
            {
                TempData["ErrorMessage"] = "Bu kursa kayıtlı öğrenciler bulunduğu için silemezsiniz.";
                return RedirectToAction(nameof(Dashboard));
            }
            var result = await _courseService.DeleteCourseAsync(id);
            if (result.Succeeded) TempData["SuccessMessage"] = "Kurs başarıyla silindi.";
            else TempData["ErrorMessage"] = "Kurs silinirken bir hata oluştu: " + (result.Errors.Any() ? result.Errors.First().Description : "Bilinmeyen bir hata.");
            return RedirectToAction(nameof(Dashboard));
        }

        public async Task<IActionResult> ManageCourseVideos(int courseId)
        {
            var course = await _courseService.GetCourseByIdAsync(courseId);
            if (course == null) return NotFound($"Kurs ID {courseId} bulunamadı.");
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId) return Forbid("Bu kursun videolarını yönetme yetkiniz yok.");

            var videos = await _courseService.GetVideosForCourseAsync(courseId);
            var videoViewModels = videos.Select(v => new CourseVideoViewModel
            {
                Id = v.Id,
                CourseId = v.CourseId,
                Title = v.Title,
                Description = v.Description,
                VideoUrl = v.VideoUrl,
                Order = v.Order,
                DurationString = v.Duration.ToString(@"hh\:mm\:ss"),
                UploadDate = v.UploadDate
            }).OrderBy(v => v.Order).ToList();

            ViewBag.CourseTitle = course.Title;
            ViewBag.CourseId = course.Id;
            int nextOrder = 1;
            if (videoViewModels.Any()) nextOrder = videoViewModels.Max(v => v.Order) + 1;
            ViewBag.NewVideoModel = new CourseVideoViewModel { CourseId = courseId, Order = nextOrder, DurationString = "00:00:00" };
            return View(videoViewModels);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestFormLimits(ValueLengthLimit = int.MaxValue, MultipartBodyLengthLimit = long.MaxValue)]
        public async Task<IActionResult> AddCourseVideo(CourseVideoViewModel formVideoModel)
        {
            _logger.LogInformation("AddCourseVideo POST. Bound CourseId: {CourseId}, Title: {VideoTitle}", formVideoModel.CourseId, formVideoModel.Title);

            if (formVideoModel.CourseId == 0)
            {
                _logger.LogError("AddCourseVideo: formVideoModel.CourseId is 0. Binding failure or incorrect value from form.");
                TempData["ErrorMessage"] = "Video eklenecek kurs ID'si belirtilmemiş (ID 0 geldi).";
                return RedirectToAction(nameof(Dashboard));
            }

            var course = await _courseService.GetCourseByIdAsync(formVideoModel.CourseId);
            if (course == null)
            {
                TempData["ErrorMessage"] = $"Video eklenecek {formVideoModel.CourseId} ID'li kurs bulunamadı.";
                return RedirectToAction(nameof(ManageCourseVideos), new { courseId = formVideoModel.CourseId });
            }
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId) return Forbid("Bu kursa video ekleme yetkiniz yok.");

            if (formVideoModel.VideoFile == null || formVideoModel.VideoFile.Length == 0)
            {
                ModelState.AddModelError(nameof(formVideoModel.VideoFile), "Lütfen bir video dosyası seçin.");
            }
            formVideoModel.Duration = TimeSpan.Zero;
            if (!string.IsNullOrWhiteSpace(formVideoModel.DurationString) && formVideoModel.DurationString != "00:00:00")
            {
                if (TimeSpan.TryParse(formVideoModel.DurationString, out TimeSpan duration)) { formVideoModel.Duration = duration; }
                else { ModelState.AddModelError(nameof(formVideoModel.DurationString), "Geçerli bir süre formatı girin (örn: 00:15:30)."); }
            }

            if (ModelState.IsValid)
            {
                string? videoPath = null;
                try
                {
                    if (formVideoModel.VideoFile == null) throw new InvalidOperationException("VideoFile null olmamalıydı.");
                    videoPath = await _fileService.SaveFileAsync(formVideoModel.VideoFile, FileType.CourseVideo);
                    await _courseService.AddVideoToCourseAsync(formVideoModel.CourseId, formVideoModel, videoPath);
                    TempData["SuccessMessage"] = $"'{formVideoModel.Title}' adlı video başarıyla eklendi.";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error adding video. CourseId: {CourseId}, VideoTitle: {VideoTitle}", formVideoModel.CourseId, formVideoModel.Title);
                    TempData["ErrorMessage"] = $"Video eklenirken bir hata oluştu: {ex.Message}";
                    if (!string.IsNullOrEmpty(videoPath)) { try { _fileService.DeleteFile(videoPath); } catch (Exception dex) { _logger.LogError(dex, "Failed to delete partially uploaded file."); } }
                }
                return RedirectToAction(nameof(ManageCourseVideos), new { courseId = formVideoModel.CourseId });
            }

            _logger.LogWarning("AddCourseVideo: ModelState invalid. CourseId: {CourseId}. Errors: {Errors}", formVideoModel.CourseId, string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            var existingVideos = await _courseService.GetVideosForCourseAsync(formVideoModel.CourseId);
            var videoViewModelsList = existingVideos.Select(v => new CourseVideoViewModel
            { Id = v.Id, CourseId = v.CourseId, Title = v.Title, Description = v.Description, VideoUrl = v.VideoUrl, Order = v.Order, DurationString = v.Duration.ToString(@"hh\:mm\:ss"), UploadDate = v.UploadDate })
                .OrderBy(v => v.Order).ToList();

            var originalCourseForViewBag = await _courseService.GetCourseByIdAsync(formVideoModel.CourseId);
            ViewBag.CourseTitle = originalCourseForViewBag?.Title ?? "Bilinmeyen Kurs (ID: " + formVideoModel.CourseId + ")";
            ViewBag.CourseId = formVideoModel.CourseId;
            ViewBag.NewVideoModel = formVideoModel;
            return View("ManageCourseVideos", videoViewModelsList);
        }

        public async Task<IActionResult> EditCourseVideo(int videoId)
        {
            // ... (Bu metot bir önceki tam kodunuzdaki gibi kalabilir, parametre adı 'model' idi) ...
            var video = await _courseService.GetCourseVideoByIdAsync(videoId);
            if (video == null) return NotFound("Video bulunamadı.");
            var course = await _courseService.GetCourseByIdAsync(video.CourseId);
            if (course == null) return NotFound("İlişkili kurs bulunamadı.");
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId) return Forbid("Bu videoyu düzenleme yetkiniz yok.");
            var model = new CourseVideoViewModel
            {
                Id = video.Id,
                CourseId = video.CourseId,
                Title = video.Title,
                Description = video.Description,
                VideoUrl = video.VideoUrl,
                Order = video.Order,
                DurationString = video.Duration.ToString(@"hh\:mm\:ss")
            };
            ViewBag.CourseTitle = course.Title;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestFormLimits(ValueLengthLimit = int.MaxValue, MultipartBodyLengthLimit = long.MaxValue)]
        public async Task<IActionResult> EditCourseVideo(int videoId, CourseVideoViewModel model)
        {
            // ... (Bu metot bir önceki tam kodunuzdaki gibi kalabilir, parametre adı 'model' idi) ...
            if (videoId != model.Id) return BadRequest();
            var existingVideo = await _courseService.GetCourseVideoByIdAsync(videoId);
            if (existingVideo == null) return NotFound("Güncellenecek video bulunamadı.");
            var course = await _courseService.GetCourseByIdAsync(existingVideo.CourseId);
            if (course == null) return NotFound("İlişkili kurs bulunamadı.");
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId) return Forbid("Bu videoyu düzenleme yetkiniz yok.");

            model.Duration = TimeSpan.Zero;
            if (!string.IsNullOrWhiteSpace(model.DurationString))
            {
                if (TimeSpan.TryParse(model.DurationString, out TimeSpan duration)) { model.Duration = duration; }
                else { ModelState.AddModelError(nameof(model.DurationString), "Geçerli bir süre formatı girin (örn: 00:15:30)."); }
            }

            if (ModelState.IsValid)
            {
                string? newVideoPath = existingVideo.VideoUrl;
                if (model.VideoFile != null && model.VideoFile.Length > 0)
                {
                    try
                    {
                        newVideoPath = await _fileService.SaveFileAsync(model.VideoFile, FileType.CourseVideo, existingVideo.VideoUrl);
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("VideoFile", $"Video dosyası güncellenirken hata: {ex.Message}");
                        ViewBag.CourseTitle = course.Title; model.VideoUrl = existingVideo.VideoUrl; return View(model);
                    }
                }
                await _courseService.UpdateVideoInCourseAsync(videoId, model, newVideoPath);
                TempData["SuccessMessage"] = $"'{model.Title}' adlı video başarıyla güncellendi.";
                return RedirectToAction(nameof(ManageCourseVideos), new { courseId = existingVideo.CourseId });
            }
            ViewBag.CourseTitle = course.Title; model.VideoUrl = existingVideo.VideoUrl;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourseVideo(int videoId, int courseId)
        {
            // ... (Bu metot bir önceki tam kodunuzdaki gibi kalabilir) ...
            var video = await _courseService.GetCourseVideoByIdAsync(videoId);
            if (video == null) { TempData["ErrorMessage"] = "Silinecek video bulunamadı."; return RedirectToAction(nameof(ManageCourseVideos), new { courseId }); }
            var course = await _courseService.GetCourseByIdAsync(video.CourseId);
            if (course == null) return NotFound("İlişkili kurs bulunamadı.");
            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId)
            {
                TempData["ErrorMessage"] = "Bu videoyu silme yetkiniz yok.";
                return RedirectToAction(nameof(ManageCourseVideos), new { courseId = video.CourseId });
            }
            try
            {
                await _courseService.DeleteVideoFromCourseAsync(videoId);
                TempData["SuccessMessage"] = "Video başarıyla silindi.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Video silinirken bir hata oluştu: {ex.Message}";
            }
            return RedirectToAction(nameof(ManageCourseVideos), new { courseId = video.CourseId });
        }




        [HttpGet]
        [Route("Teacher/GetEnrolledStudents/{courseId}")]
        public async Task<IActionResult> GetEnrolledStudents(int courseId)
        {
            _logger.LogInformation("API: Fetching enrolled students with detailed progress for Course ID: {CourseId}", courseId);

            var course = await _context.Courses
                                   .Include(c => c.Teacher)
                                   .Include(c => c.CourseVideos)
                                   .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
            {
                _logger.LogWarning("API GetEnrolledStudents: Course with ID {CourseId} not found.", courseId);
                return NotFound(new { message = "Kurs bulunamadı." });
            }

            var currentUserId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && course.TeacherId != currentUserId)
            {
                _logger.LogWarning("API User {UserId} attempted to get enrolled students for unauthorized course {CourseId}.", currentUserId, courseId);
                return Forbid("Bu kursun öğrencilerini görme yetkiniz yok.");
            }

            var enrollments = await _context.Enrollments
                                    .Where(e => e.CourseId == courseId)
                                    .Include(e => e.Student)
                                    .OrderBy(e => e.Student!.LastName)
                                    .ThenBy(e => e.Student!.FirstName)
                                    .ToListAsync();

            if (!enrollments.Any())
            {
                _logger.LogInformation("API No enrollments found for course ID: {CourseId}", courseId);
                return Ok(new List<object>());
            }

            var studentDetailsList = new List<object>();
            var courseVideoIds = course.CourseVideos.Select(cv => cv.Id).ToList();

            foreach (var enrollment in enrollments)
            {
                if (enrollment.Student == null)
                {
                    _logger.LogWarning("Skipping enrollment for course {CourseId} due to null student. EnrollmentId: {EnrollmentId}", courseId, enrollment.Id);
                    continue;
                }

                var videoProgressesForStudent = new List<object>();
                if (courseVideoIds.Any())
                {
                    var studentVideoProgressData = await _context.StudentVideoProgresses
                        .Where(svp => svp.StudentId == enrollment.StudentId && courseVideoIds.Contains(svp.VideoId))
                        .Include(svp => svp.Video) // Video başlığını almak için
                        .ToListAsync();


                    foreach (var videoInCourse in course.CourseVideos.OrderBy(v => v.Order))
                    {
                        var progress = studentVideoProgressData.FirstOrDefault(svp => svp.VideoId == videoInCourse.Id);
                        videoProgressesForStudent.Add(new
                        {
                            videoId = videoInCourse.Id,
                            videoTitle = videoInCourse.Title,
                            watchPercentage = progress?.WatchPercentage ?? 0,
                            isCompleted = progress?.IsCompleted ?? false,
                            // ActiveWatchTimeSeconds yerine TimeSpentOnPageSeconds kullanıyoruz
                            timeSpentOnPageSeconds = progress?.TimeSpentOnPageSeconds ?? 0,
                            lastWatchedPositionSeconds = progress?.LastWatchedPositionSeconds ?? 0
                        });
                    }
                }

                studentDetailsList.Add(new
                {
                    studentId = enrollment.Student.Id,
                    fullName = $"{enrollment.Student.FirstName} {enrollment.Student.LastName}".Trim(),
                    email = enrollment.Student.Email,
                    profilePictureUrl = enrollment.Student.ProfilePictureUrl ?? "/images/default_avatar.png",
                    enrollmentDate = enrollment.EnrollmentDate.ToString("dd MMM, yyyy HH:mm"),
                    courseCompletionPercentage = enrollment.CourseCompletionPercentage,
                    isCourseCompleted = enrollment.IsCourseCompleted,
                    totalTimeSpentOnCourseSeconds = enrollment.TotalTimeSpentOnCourseSeconds,
                    videoProgresses = videoProgressesForStudent
                });
            }
            _logger.LogInformation("API Returning {Count} student details for course ID: {CourseId}", studentDetailsList.Count, courseId);
            return Ok(studentDetailsList);
        }

        [HttpGet]
        public IActionResult Chat()
        {
            _logger.LogInformation("Teacher (or Admin acting as Teacher) navigating to Chat page.");
            return View("../Student/Chat");
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
