using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPlatformu.Models.Entities // Namespace'inizi kontrol edin
{
    public class StudentVideoProgress
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;
        [ForeignKey("StudentId")]
        public virtual User? Student { get; set; }

        [Required]
        public int VideoId { get; set; }
        [ForeignKey("VideoId")]
        public virtual CourseVideo? Video { get; set; }

        // Videoda ulaşılan en son maksimum saniye (video tamamlanana kadar güncellenir)
        public int LastWatchedPositionSeconds { get; set; } = 0;

        // Video sayfasında (sekme aktif ve odakta iken) geçirilen toplam saniye
        // Video oynasa da duraklatılmış da olsa bu süre artar.
        public int TimeSpentOnPageSeconds { get; set; } = 0;

        // Videonun izlenme yüzdesi (LastWatchedPositionSeconds'a göre hesaplanır, tamamlandıktan sonra %100'de sabit kalır)
        [Range(0, 100)]
        public double WatchPercentage { get; set; } = 0.0;

        // Video tamamlandı mı? (Bir kere true olunca true kalır)
        public bool IsCompleted { get; set; } = false;

        // Videonun ilk izlenme tarihi (İlk izleme kaydı oluşturulduğunda set edilecek)
        public DateTime FirstWatchedDate { get; set; }

        // Bu kayda/videoya en son ne zaman erişildiği veya güncellendiği
        public DateTime LastAccessDate { get; set; } = DateTime.UtcNow;

        // Video kaç kez sonuna kadar izlendi/tamamlandı
        public int PlayCount { get; set; } = 0;
    }
}
