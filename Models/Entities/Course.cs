using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPlatformu.Models.Entities
{
    public class Course
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Başlık alanı zorunludur.")]
        [StringLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açıklama alanı zorunludur.")]
        [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
        public string Description { get; set; } = string.Empty;

        [StringLength(255)]
        public string? CoverImageUrl { get; set; } // Kapak görseli URL'si

        [Required(ErrorMessage = "Fiyat alanı zorunludur.")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue, ErrorMessage = "Fiyat negatif olamaz.")]
        public decimal Price { get; set; }

        [Required]
        public string TeacherId { get; set; } = string.Empty; // User tablosuna Foreign Key (IdentityUser string Id kullanır)
        [ForeignKey("TeacherId")]
        public virtual User? Teacher { get; set; } // Öğretmen

        public DateTime CreationDate { get; set; } = DateTime.UtcNow;
        public DateTime LastUpdatedDate { get; set; } = DateTime.UtcNow;
        public bool IsPublished { get; set; } = false; // Eğitim yayınlandı mı?
        public bool IsApproved { get; set; } = false; // Admin onayı (opsiyonel, gerekirse)

        // Navigation Properties
        public virtual ICollection<CourseVideo> CourseVideos { get; set; }
        public virtual ICollection<Enrollment> Enrollments { get; set; }
        public virtual ICollection<Comment> Comments { get; set; }

        public Course()
        {
            CourseVideos = new HashSet<CourseVideo>();
            Enrollments = new HashSet<Enrollment>();
            Comments = new HashSet<Comment>();
        }
    }
}