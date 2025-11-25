using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPlatformu.Models.Entities
{
    public class CourseVideo
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; } // Course tablosuna Foreign Key
        [ForeignKey("CourseId")]
        public virtual Course? Course { get; set; }

        [Required(ErrorMessage = "Video başlığı zorunludur.")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Video URL'si zorunludur.")]
        [StringLength(500)] // URL uzunluğunu ihtiyaca göre ayarlayın
        public string VideoUrl { get; set; } = string.Empty; // Videonun saklandığı yerin URL'si

        [StringLength(1000)]
        public string? Description { get; set; } // Video için kısa açıklama

        public int Order { get; set; } = 0; // Videoların kurs içindeki sıralaması

        public TimeSpan Duration { get; set; } = TimeSpan.Zero; // Video süresi (opsiyonel)

        public DateTime UploadDate { get; set; } = DateTime.UtcNow;
    }
}