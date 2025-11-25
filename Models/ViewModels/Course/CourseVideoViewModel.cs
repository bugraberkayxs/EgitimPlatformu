using Microsoft.AspNetCore.Http;
using System;
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Course
{
    public class CourseVideoViewModel
    {
        public int Id { get; set; } // Video ID'si (düzenleme için)
        public int CourseId { get; set; } // Ait olduğu kursun ID'si

        [Required(ErrorMessage = "Video başlığı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Video Başlığı")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Video Açıklaması (Opsiyonel)")]
        public string? Description { get; set; }

        [Display(Name = "Video Dosyası")]
        public IFormFile? VideoFile { get; set; } // Yeni video yüklemek veya değiştirmek için

        public string? VideoUrl { get; set; } // Mevcut video URL'si (görüntüleme için)

        [Required(ErrorMessage = "Video sırası zorunludur.")]
        [Range(0, int.MaxValue, ErrorMessage = "Sıra negatif olamaz.")]
        [Display(Name = "Görüntülenme Sırası")]
        public int Order { get; set; } = 0;

        [Display(Name = "Video Süresi (örn: 00:15:30)")]
        [RegularExpression(@"^(?:(?:([01]?\d|2[0-3]):)?([0-5]?\d):)?([0-5]?\d)$", ErrorMessage = "Geçerli bir süre formatı girin (HH:MM:SS, MM:SS, veya SS).")]
        public string DurationString { get; set; } = "00:00:00"; // Kullanıcıdan string olarak alıp TimeSpan'e çevireceğiz

        [ScaffoldColumn(false)] // Bu alan formda gösterilmeyecek, servis tarafında set edilecek.
        public TimeSpan Duration { get; set; } = TimeSpan.Zero;

        public DateTime UploadDate { get; set; }
    }
}