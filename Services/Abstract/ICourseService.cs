using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Course;
// veya CommentViewModel direkt ViewModels altında değilse
// using EgitimPlatformu.Web.Models.ViewModels.Comment; gibi spesifik bir yol olabilir
// ama biz onu Models/ViewModels altına koymuştuk.
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using EgitimPlatformu.Models.ViewModels; // IdentityResult için

namespace EgitimPlatformu.Services.Abstract
{
    public interface ICourseService
    {
        Task<Course?> GetCourseByIdAsync(int courseId);
        Task<Course?> GetCourseWithVideosByIdAsync(int courseId); // Videoları ile birlikte kursu getir
        Task<IEnumerable<Course>> GetAllCoursesAsync(); // Tüm kurslar (admin veya genel liste için)
        Task<IEnumerable<Course>> GetPublishedCoursesAsync(); // Sadece yayınlanmış kurslar
        Task<IEnumerable<Course>> GetCoursesByTeacherAsync(string teacherId); // Bir öğretmenin kursları
        Task<IEnumerable<Course>> GetEnrolledCoursesByStudentAsync(string studentId); // Bir öğrencinin kayıtlı olduğu kurslar
        Task<IdentityResult> CreateCourseAsync(CreateCourseViewModel model, string teacherId);
        Task<IdentityResult> UpdateCourseAsync(EditCourseViewModel model);
        Task<IdentityResult> DeleteCourseAsync(int courseId); // Soft delete düşünülebilir
        Task<bool> IsUserEnrolledAsync(int courseId, string userId);

        // Video İşlemleri
        Task<CourseVideo?> GetCourseVideoByIdAsync(int videoId);
        Task AddVideoToCourseAsync(int courseId, CourseVideoViewModel model, string videoPath);
        Task UpdateVideoInCourseAsync(int videoId, CourseVideoViewModel model, string? newVideoPath);
        Task DeleteVideoFromCourseAsync(int videoId);
        Task<IEnumerable<CourseVideo>> GetVideosForCourseAsync(int courseId);

        // Yorum İşlemleri
        Task AddCommentAsync(CommentViewModel model, string userId);
        Task<IEnumerable<Comment>> GetCommentsForCourseAsync(int courseId);

        // Admin İşlemleri
        Task<IdentityResult> ApproveCourseAsync(int courseId); // Admin onayı
        Task<IdentityResult> UnpublishCourseAsync(int courseId); // Yayından kaldırma
        Task<IdentityResult> PublishCourseAsync(int courseId); // Yayınlama

        // Arama ve Filtreleme
        Task<IEnumerable<Course>> SearchCoursesAsync(string searchTerm);
    }
}