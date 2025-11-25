using EgitimPlatformu.Models.Entities; // User, CourseVideo, Comment entity'lerini kullanmak için
using System.Collections.Generic;

namespace EgitimPlatformu.Models.ViewModels.Course
{
    public class CourseViewModel // Kurs detayları ve listeleme için kullanılabilir
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? CoverImageUrl { get; set; }
        public string? TeacherId { get; set; }
        public string? TeacherFullName { get; set; } // User entity'sinden alınacak
        public string? TeacherProfilePictureUrl { get; set; } // User entity'sinden alınacak
        public DateTime CreationDate { get; set; }

        public DateTime LastUpdatedDate { get; set; }

        public bool IsPublished { get; set; }
        public bool IsApproved { get; set; } // Admin onayı
        public int EnrolledStudentCount { get; set; } // Kayıtlı öğrenci sayısı (opsiyonel)

        public ICollection<CourseVideoViewModel> Videos { get; set; } = new List<CourseVideoViewModel>();
        public ICollection<CommentViewModel> Comments { get; set; } = new List<CommentViewModel>();

        public bool IsCurrentUserEnrolled { get; set; } = false; // Mevcut kullanıcı bu kursa kayıtlı mı?
        public bool CanCurrentUserEdit { get; set; } = false; // Mevcut kullanıcı bu kursu düzenleyebilir mi (öğretmen veya admin ise)
    }
}