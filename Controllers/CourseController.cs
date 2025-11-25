using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Course; // CheckoutViewModel ve CommentViewModel burada
using EgitimPlatformu.Models.ViewModels.Payment; // PaymentRequestViewModel burada
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Controllers
{
    public class CourseController : Controller
    {
        private readonly ICourseService _courseService;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly AppDbContext _context;
        private readonly IPaymentService _paymentService;
        private readonly ILogger<CourseController> _logger;

        public CourseController(
            ICourseService courseService,
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            AppDbContext context,
            IPaymentService paymentService,
            ILogger<CourseController> logger)
        {
            _courseService = courseService;
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _paymentService = paymentService;
            _logger = logger;
        }

        [AllowAnonymous]
        public IActionResult Index(string? searchTerm = null)
        {
            return RedirectToAction("Index", "Home", new { searchTerm });
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var courseEntity = await _courseService.GetCourseWithVideosByIdAsync(id);
            if (courseEntity == null) { _logger.LogWarning("Details: Course ID {Id} not found.", id); return NotFound("Kurs bulunamadı."); }

            var currentUserId = _userManager.GetUserId(User);
            bool isEnrolled = currentUserId != null && await _courseService.IsUserEnrolledAsync(id, currentUserId);
            bool canEdit = User.IsInRole("Admin") || (currentUserId != null && courseEntity.TeacherId == currentUserId);

            var courseViewModel = new CourseViewModel
            {
                Id = courseEntity.Id,
                Title = courseEntity.Title,
                Description = courseEntity.Description,
                Price = courseEntity.Price,
                CoverImageUrl = courseEntity.CoverImageUrl ?? "/images/default_course_cover.png",
                TeacherId = courseEntity.TeacherId,
                TeacherFullName = (courseEntity.Teacher != null) ? $"{courseEntity.Teacher.FirstName} {courseEntity.Teacher.LastName}".Trim() : "Bilinmeyen Eğitmen",
                TeacherProfilePictureUrl = courseEntity.Teacher?.ProfilePictureUrl ?? "/images/default_avatar.png",
                CreationDate = courseEntity.CreationDate,
                LastUpdatedDate = courseEntity.LastUpdatedDate,
                IsPublished = courseEntity.IsPublished,
                IsApproved = courseEntity.IsApproved,
                EnrolledStudentCount = courseEntity.Enrollments?.Count ?? 0,
                Videos = courseEntity.CourseVideos.Select(v => new CourseVideoViewModel
                {
                    Id = v.Id,
                    Title = v.Title,
                    Description = v.Description,
                    VideoUrl = (isEnrolled || canEdit) ? v.VideoUrl : null,
                    Order = v.Order,
                    Duration = v.Duration,
                    DurationString = v.Duration.ToString(@"hh\:mm\:ss")
                }).OrderBy(v => v.Order).ToList(),
                Comments = courseEntity.Comments.Where(c => c.ParentCommentId == null)
                                          .OrderByDescending(c => c.CommentDate)
                                          .Select(c => new CommentViewModel
                                          {
                                              Id = c.Id,
                                              Text = c.Text,
                                              CommentDate = c.CommentDate,
                                              UserId = c.UserId,
                                              UserFullName = (c.User != null) ? $"{c.User.FirstName} {c.User.LastName}".Trim() : "Bilinmeyen Kullanıcı",
                                              UserProfilePictureUrl = c.User?.ProfilePictureUrl ?? "/images/default_avatar.png",
                                              ParentCommentId = c.ParentCommentId,
                                              Replies = c.Replies.Select(r => new CommentViewModel { /* ... replies için de doldur ... */ Id = r.Id, Text = r.Text, CommentDate = r.CommentDate, UserId = r.UserId, UserFullName = (r.User != null) ? $"{r.User.FirstName} {r.User.LastName}".Trim() : "Bilinmeyen Kullanıcı", UserProfilePictureUrl = r.User?.ProfilePictureUrl ?? "/images/default_avatar.png" }).ToList()
                                          }).ToList(),
                IsCurrentUserEnrolled = isEnrolled,
                CanCurrentUserEdit = canEdit
            };
            ViewBag.CourseTitle = courseEntity.Title;
            return View(courseViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            _logger.LogInformation("User {UserId} attempting to enroll directly in course {CourseId}", user.Id, courseId);
            var course = await _courseService.GetCourseByIdAsync(courseId);
            if (course == null) { TempData["ErrorMessage"] = "Kayıt olunacak kurs bulunamadı."; return RedirectToAction("Index", "Home"); }
            bool isAlreadyEnrolled = await _courseService.IsUserEnrolledAsync(courseId, user.Id);
            if (isAlreadyEnrolled) { TempData["InfoMessage"] = "Bu kursa zaten kayıtlısınız."; return RedirectToAction("Watch", new { courseId = courseId }); }

            var enrollment = new Enrollment { StudentId = user.Id, CourseId = courseId, EnrollmentDate = DateTime.UtcNow, PurchasePrice = course.Price };
            _context.Enrollments.Add(enrollment);
            var result = await _context.SaveChangesAsync();

            if (result > 0) { TempData["SuccessMessage"] = $"'{course.Title}' adlı kursa başarıyla kaydoldunuz!"; return RedirectToAction("Watch", new { courseId = courseId }); }
            else { TempData["ErrorMessage"] = "Kursa kayıt sırasında bir veritabanı hatası oluştu."; return RedirectToAction("Details", new { id = courseId }); }
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var course = await _courseService.GetCourseByIdAsync(courseId);
            if (course == null) return NotFound("Kurs bulunamadı.");
            if (await _courseService.IsUserEnrolledAsync(courseId, user.Id))
            {
                TempData["InfoMessage"] = "Bu kursa zaten kayıtlısınız.";
                return RedirectToAction("Details", new { id = courseId });
            }
            var model = new CheckoutViewModel
            {
                CourseId = course.Id,
                CourseTitle = course.Title,
                Price = course.Price,
                CoverImageUrl = course.CoverImageUrl ?? "/images/default_course_cover.png"
            };
            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(CheckoutViewModel checkoutModel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var course = await _courseService.GetCourseByIdAsync(checkoutModel.CourseId);
            if (course == null)
            {
                ModelState.AddModelError("", "Kurs bulunamadı.");
                return View("Checkout", checkoutModel);
            }

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("ProcessPayment: ModelState is invalid for CourseId {CourseId}.", checkoutModel.CourseId);
                return View("Checkout", checkoutModel);
            }

            var paymentRequest = new PaymentRequestViewModel
            {
                StudentId = user.Id,
                CourseId = checkoutModel.CourseId,
                Amount = checkoutModel.Price,
                CourseTitle = checkoutModel.CourseTitle,
                CheckoutDetails = checkoutModel
            };

            var paymentProcessingResult = await _paymentService.ProcessPaymentAsync(paymentRequest);

            if (paymentProcessingResult.Success)
            {
                var enrollment = new Enrollment
                {
                    StudentId = user.Id,
                    CourseId = checkoutModel.CourseId,
                    EnrollmentDate = DateTime.UtcNow,
                    PurchasePrice = checkoutModel.Price
                };
                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"'{course.Title}' kursuna ödemeniz alındı ve kaydınız tamamlandı!";
                return RedirectToAction("Watch", new { courseId = checkoutModel.CourseId });
            }
            else
            {
                ModelState.AddModelError("", paymentProcessingResult.Message ?? "Ödeme işlemi sırasında bir hata oluştu.");
                _logger.LogWarning("ProcessPayment: Payment failed for CourseId {CourseId}. Message: {PaymentMessage}", checkoutModel.CourseId, paymentProcessingResult.Message);
                return View("Checkout", checkoutModel);
            }
        }

        [Authorize]
        public async Task<IActionResult> Watch(int courseId, int? videoId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var course = await _courseService.GetCourseWithVideosByIdAsync(courseId);
            if (course == null) return NotFound("Kurs bulunamadı.");
            bool isEnrolled = await _courseService.IsUserEnrolledAsync(courseId, user.Id);
            bool canWatchAsOwnerOrAdmin = User.IsInRole("Admin") || (course.TeacherId == user.Id);
            if (!isEnrolled && !canWatchAsOwnerOrAdmin)
            {
                TempData["ErrorMessage"] = "Bu kursu izleyebilmek için önce kayıt olmanız gerekmektedir.";
                return RedirectToAction("Details", new { id = courseId });
            }
            CourseVideoViewModel? currentVideoVM = null;
            var orderedVideos = course.CourseVideos.OrderBy(v => v.Order).ToList();
            if (videoId.HasValue)
            {
                var selectedVideo = orderedVideos.FirstOrDefault(v => v.Id == videoId.Value);
                if (selectedVideo != null) currentVideoVM = new CourseVideoViewModel { Id = selectedVideo.Id, Title = selectedVideo.Title, Description = selectedVideo.Description, VideoUrl = selectedVideo.VideoUrl, Order = selectedVideo.Order, Duration = selectedVideo.Duration, DurationString = selectedVideo.Duration.ToString(@"hh\:mm\:ss") };
            }
            else if (orderedVideos.Any())
            {
                var firstVideo = orderedVideos.First();
                currentVideoVM = new CourseVideoViewModel { Id = firstVideo.Id, Title = firstVideo.Title, Description = firstVideo.Description, VideoUrl = firstVideo.VideoUrl, Order = firstVideo.Order, Duration = firstVideo.Duration, DurationString = firstVideo.Duration.ToString(@"hh\:mm\:ss") };
            }
            var courseViewModel = new CourseViewModel
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,
                Videos = orderedVideos.Select(v => new CourseVideoViewModel { Id = v.Id, Title = v.Title, Order = v.Order, DurationString = v.Duration.ToString(@"hh\:mm\:ss"), VideoUrl = v.VideoUrl }).ToList(),
                IsCurrentUserEnrolled = isEnrolled,
                CanCurrentUserEdit = canWatchAsOwnerOrAdmin
            };
            ViewBag.CurrentVideo = currentVideoVM; ViewBag.CourseTitle = course.Title;
            return View(courseViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> AddComment(CommentViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();
            if (ModelState.IsValid)
            {
                var course = await _courseService.GetCourseByIdAsync(model.CourseId);
                if (course == null) { TempData["ErrorMessage"] = "Yorum yapılacak kurs bulunamadı."; return RedirectToAction("Index", "Home"); }
                bool isEnrolled = await _courseService.IsUserEnrolledAsync(model.CourseId, user.Id);
                bool isTeacherOrAdmin = User.IsInRole("Admin") || (course.TeacherId == user.Id);
                if (!isEnrolled && !isTeacherOrAdmin)
                {
                    TempData["ErrorMessage"] = "Yorum yapabilmek için bu kursa kayıtlı olmanız veya kursun sahibi/admini olmanız gerekmektedir.";
                    return RedirectToAction("Details", new { id = model.CourseId });
                }
                await _courseService.AddCommentAsync(model, user.Id);
                TempData["SuccessMessage"] = "Yorumunuz başarıyla eklendi.";
                return RedirectToAction("Details", new { id = model.CourseId });
            }
            TempData["ErrorMessage"] = "Yorum eklenirken bir hata oluştu.";
            return RedirectToAction("Details", new { id = model.CourseId });
        }
    }
}
