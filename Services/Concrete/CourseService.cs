// Dosya Yolu: Services/Concrete/CourseService.cs
using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels;
using EgitimPlatformu.Models.ViewModels.Course;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Concrete // Namespace'inizi kontrol edin
{
    public class CourseService : ICourseService
    {
        private readonly AppDbContext _context;
        private readonly IFileService _fileService;
        private readonly UserManager<User> _userManager;

        public CourseService(AppDbContext context, IFileService fileService, UserManager<User> userManager)
        {
            _context = context;
            _fileService = fileService;
            _userManager = userManager;
        }

        // Temel kurs bilgilerini ve öğretmenini getirir. Enrollments'ı da ekleyelim, çünkü sıkça ihtiyaç duyuluyor.
        public async Task<Course?> GetCourseByIdAsync(int courseId)
        {
            return await _context.Courses
                                 .Include(c => c.Teacher)
                                 .Include(c => c.Enrollments) // EKLENDİ
                                 .FirstOrDefaultAsync(c => c.Id == courseId);
        }

        // Kurs detayları için (videolar, yorumlar, kayıtlar)
        public async Task<Course?> GetCourseWithVideosByIdAsync(int courseId)
        {
            return await _context.Courses
                                 .Include(c => c.Teacher)
                                 .Include(c => c.CourseVideos.OrderBy(v => v.Order))
                                 .Include(c => c.Comments).ThenInclude(comment => comment.User)
                                 .Include(c => c.Enrollments) // Zaten vardı, doğru.
                                 .FirstOrDefaultAsync(c => c.Id == courseId);
        }

        // Tüm kursları getirir (Admin paneli, arama sonuçları vb.)
        public async Task<IEnumerable<Course>> GetAllCoursesAsync()
        {
            return await _context.Courses
                                 .Include(c => c.Teacher)
                                 .Include(c => c.Enrollments) // Zaten vardı, doğru.
                                 .OrderByDescending(c => c.CreationDate)
                                 .ToListAsync();
        }

        // Sadece yayınlanmış ve onaylanmış kursları getirir (Ana sayfa, kurs listesi)
        public async Task<IEnumerable<Course>> GetPublishedCoursesAsync()
        {
            return await _context.Courses
                                 .Where(c => c.IsPublished && c.IsApproved)
                                 .Include(c => c.Teacher)
                                 .Include(c => c.Enrollments) // <<--- BURASI ÖNEMLİ, EKLENDİ!
                                 .OrderByDescending(c => c.CreationDate)
                                 .ToListAsync();
        }

        // Bir öğretmenin kurslarını getirir (Öğretmen paneli)
        public async Task<IEnumerable<Course>> GetCoursesByTeacherAsync(string teacherId)
        {
            return await _context.Courses
                                 .Where(c => c.TeacherId == teacherId)
                                 .Include(c => c.Teacher)
                                 .Include(c => c.Enrollments) // Zaten vardı, doğru.
                                 .OrderByDescending(c => c.CreationDate)
                                 .ToListAsync();
        }

        // Öğrencinin kayıtlı olduğu kursları getirir
        public async Task<IEnumerable<Course>> GetEnrolledCoursesByStudentAsync(string studentId)
        {
            // Bu metot zaten enrollments üzerinden gidip kursları çektiği için enrollments'ı ayrıca include etmeye gerek yok.
            // Ancak kursun öğretmenini ve diğer bilgilerini çekmek için Include'lar doğru.
            return await _context.Enrollments
                                 .Where(e => e.StudentId == studentId)
                                 .Include(e => e.Course)
                                    .ThenInclude(c => c!.Teacher)
                                 .Include(e => e.Course) // Kursu tekrar include edip enrollments'ı da alalım ki öğrenci sayısı görünsün.
                                    .ThenInclude(c => c!.Enrollments) // <<--- ÖĞRENCİNİN KURS LİSTESİNDE DE SAYIYI GÖRMEK İÇİN EKLENDİ
                                 .Select(e => e.Course!)
                                 .OrderByDescending(c => c.CreationDate)
                                 .Distinct() // Aynı kurs birden fazla gelmesin (gerçi enrollments unique olmalı)
                                 .ToListAsync();
        }

        // Kurs arama sonuçları
        public async Task<IEnumerable<Course>> SearchCoursesAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                // Boş arama ise yayınlanmış kursları (enrollments ile birlikte) getir.
                return await GetPublishedCoursesAsync();
            }

            var lowerSearchTerm = searchTerm.ToLower();
            return await _context.Courses
                                 .Where(c => c.IsPublished && c.IsApproved &&
                                             (c.Title.ToLower().Contains(lowerSearchTerm) ||
                                              c.Description.ToLower().Contains(lowerSearchTerm) ||
                                              (c.Teacher != null && (c.Teacher.FirstName + " " + c.Teacher.LastName).ToLower().Contains(lowerSearchTerm))))
                                 .Include(c => c.Teacher)
                                 .Include(c => c.Enrollments) // Zaten vardı, doğru.
                                 .OrderByDescending(c => c.CreationDate)
                                 .ToListAsync();
        }

        // --- Diğer Metotlar (CreateCourseAsync, UpdateCourseAsync, DeleteCourseAsync, Video/Yorum/Admin İşlemleri) ---
        // Bu metotlar genellikle tek bir kurs üzerinde işlem yapar ve direkt olarak
        // Enrollments listesini döndürmezler, bu yüzden onlarda `.Include(c => c.Enrollments)`
        // eklemesi şu an için şart değil, ihtiyaç duyulursa eklenebilir.
        // Örneğin DeleteCourseConfirmed içinde zaten enrollments'ı ayrıca yüklüyoruz.

        // ... (CourseService.cs dosyasının geri kalanı, sizin paylaştığınız gibi kalabilir) ...
        // Örneğin CreateCourseAsync:
        public async Task<IdentityResult> CreateCourseAsync(CreateCourseViewModel model, string teacherId)
        {
            // ... (Bu metodun içeriği aynı kalabilir) ...
            if (model.CoverImageFile != null)
            {
                try
                {
                    model.CoverImageUrl = await _fileService.SaveFileAsync(model.CoverImageFile, FileType.CourseCoverImage);
                }
                catch (Exception ex)
                {
                    return IdentityResult.Failed(new IdentityError { Description = $"Kapak resmi yüklenirken hata oluştu: {ex.Message}" });
                }
            }
            var course = new Course
            {
                Title = model.Title,
                Description = model.Description,
                Price = model.Price,
                TeacherId = teacherId,
                CoverImageUrl = model.CoverImageUrl,
                CreationDate = DateTime.UtcNow,
                LastUpdatedDate = DateTime.UtcNow,
                IsPublished = false,
                IsApproved = false
                
            };
            await _context.Courses.AddAsync(course);
            var result = await _context.SaveChangesAsync();
            return result > 0 ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Kurs oluşturulamadı." });
        }

        // AddVideoToCourseAsync gibi metotlar da aynı kalabilir.
        public async Task AddVideoToCourseAsync(int courseId, CourseVideoViewModel model, string videoPath)
        {
            var courseVideo = new CourseVideo
            {
                CourseId = courseId,
                Title = model.Title,
                Description = model.Description,
                VideoUrl = videoPath,
                Order = model.Order,
                Duration = model.Duration,
                UploadDate = DateTime.UtcNow
            };
            await _context.CourseVideos.AddAsync(courseVideo);
            await _context.SaveChangesAsync();
        }
        // ... (Diğer tüm metotlar sizin son paylaştığınız CourseService.cs kodundaki gibi)
        // ÖNEMLİ: Sadece yukarıda `.Include(c => c.Enrollments)` eklediğim metotları güncelleyin,
        // diğer metotlarınızın içeriğini değiştirmeyin.
        // Aşağıya sizin paylaştığınız geri kalan metotları ekliyorum, kontrol edebilirsiniz.

        public async Task<IdentityResult> UpdateCourseAsync(EditCourseViewModel model)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == model.Id); // GetCourseByIdAsync yerine direkt context kullandım, Include'lara dikkat!
            if (course == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "Kurs bulunamadı." });
            }
            // ... (UpdateCourseAsync'in geri kalanı)
            if (model.CoverImageFile != null)
            {
                try
                {
                    course.CoverImageUrl = await _fileService.SaveFileAsync(model.CoverImageFile, FileType.CourseCoverImage, course.CoverImageUrl);
                }
                catch (Exception ex)
                {
                    return IdentityResult.Failed(new IdentityError { Description = $"Kapak resmi güncellenirken hata oluştu: {ex.Message}" });
                }
            }
            course.Title = model.Title;
            course.Description = model.Description;
            course.Price = model.Price;
            course.IsPublished = model.IsPublished;
            course.LastUpdatedDate = DateTime.UtcNow;
            _context.Courses.Update(course);
            var result = await _context.SaveChangesAsync();
            return result > 0 ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Kurs güncellenemedi." });
        }

        public async Task<IdentityResult> DeleteCourseAsync(int courseId)
        {
            var course = await _context.Courses.Include(c => c.CourseVideos).FirstOrDefaultAsync(c => c.Id == courseId);
            if (course == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "Kurs bulunamadı." });
            }
            if (!string.IsNullOrEmpty(course.CoverImageUrl))
            {
                _fileService.DeleteFile(course.CoverImageUrl);
            }
            foreach (var video in course.CourseVideos.ToList())
            {
                if (!string.IsNullOrEmpty(video.VideoUrl))
                {
                    _fileService.DeleteFile(video.VideoUrl);
                }
                _context.CourseVideos.Remove(video);
            }
            _context.Courses.Remove(course);
            var result = await _context.SaveChangesAsync();
            return result > 0 ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Kurs silinemedi." });
        }

        public async Task<bool> IsUserEnrolledAsync(int courseId, string userId)
        {
            return await _context.Enrollments.AnyAsync(e => e.CourseId == courseId && e.StudentId == userId);
        }

        public async Task<CourseVideo?> GetCourseVideoByIdAsync(int videoId)
        {
            return await _context.CourseVideos.FindAsync(videoId);
        }

        public async Task UpdateVideoInCourseAsync(int videoId, CourseVideoViewModel model, string? newVideoPath)
        {
            var video = await GetCourseVideoByIdAsync(videoId);
            if (video == null) return;
            video.Title = model.Title;
            video.Description = model.Description;
            video.Order = model.Order;
            video.Duration = model.Duration;
            if (!string.IsNullOrEmpty(newVideoPath))
            {
                video.VideoUrl = newVideoPath;
            }
            _context.CourseVideos.Update(video);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteVideoFromCourseAsync(int videoId)
        {
            var video = await GetCourseVideoByIdAsync(videoId);
            if (video == null) return;
            if (!string.IsNullOrEmpty(video.VideoUrl))
            {
                _fileService.DeleteFile(video.VideoUrl);
            }
            _context.CourseVideos.Remove(video);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<CourseVideo>> GetVideosForCourseAsync(int courseId)
        {
            return await _context.CourseVideos
                                 .Where(v => v.CourseId == courseId)
                                 .OrderBy(v => v.Order)
                                 .ToListAsync();
        }

        public async Task AddCommentAsync(CommentViewModel model, string userId)
        {
            var comment = new Comment
            {
                CourseId = model.CourseId,
                UserId = userId,
                Text = model.Text,
                ParentCommentId = model.ParentCommentId,
                CommentDate = DateTime.UtcNow
            };
            await _context.Comments.AddAsync(comment);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Comment>> GetCommentsForCourseAsync(int courseId)
        {
            return await _context.Comments
                                 .Where(c => c.CourseId == courseId && c.ParentCommentId == null)
                                 .Include(c => c.User)
                                 .Include(c => c.Replies).ThenInclude(r => r.User)
                                 .OrderByDescending(c => c.CommentDate)
                                 .ToListAsync();
        }

        public async Task<IdentityResult> ApproveCourseAsync(int courseId)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId); // GetCourseByIdAsync yerine
            if (course == null) return IdentityResult.Failed(new IdentityError { Description = "Kurs bulunamadı." });
            course.IsApproved = true;
            course.LastUpdatedDate = DateTime.UtcNow;
            _context.Courses.Update(course);
            var result = await _context.SaveChangesAsync();
            return result > 0 ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Kurs onaylanamadı." });
        }
        public async Task<IdentityResult> PublishCourseAsync(int courseId)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId); // GetCourseByIdAsync yerine
            if (course == null) return IdentityResult.Failed(new IdentityError { Description = "Kurs bulunamadı." });
            if (!course.IsApproved)
            {
                return IdentityResult.Failed(new IdentityError { Description = "Kurs yayınlanmadan önce onaylanmalıdır." });
            }
            course.IsPublished = true;
            course.LastUpdatedDate = DateTime.UtcNow;
            _context.Courses.Update(course);
            var result = await _context.SaveChangesAsync();
            return result > 0 ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Kurs yayınlanamadı." });
        }

        public async Task<IdentityResult> UnpublishCourseAsync(int courseId)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId); // GetCourseByIdAsync yerine
            if (course == null) return IdentityResult.Failed(new IdentityError { Description = "Kurs bulunamadı." });
            course.IsPublished = false;
            course.LastUpdatedDate = DateTime.UtcNow;
            _context.Courses.Update(course);
            var result = await _context.SaveChangesAsync();
            return result > 0 ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Kurs yayından kaldırılamadı." });
        }
    }
}