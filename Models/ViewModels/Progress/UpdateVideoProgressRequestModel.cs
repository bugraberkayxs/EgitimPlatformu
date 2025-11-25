using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Progress // Namespace'inizi kontrol edin
{
    public class UpdateVideoProgressRequestModel
    {
        [Required]
        public int VideoId { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int LastWatchedPositionSeconds { get; set; }

        // Bu güncelleme periyodunda video sayfasında (odakta) geçirilen ek süre (saniye)
        [Range(0, int.MaxValue)]
        public int TimeOnPageDeltaSeconds { get; set; } = 0;

        public bool? IsCompletedOverride { get; set; } // İstemciden video bitti bilgisi
    }
}
