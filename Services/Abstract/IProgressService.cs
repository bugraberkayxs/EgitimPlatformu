using EgitimPlatformu.Models.ViewModels.Progress;
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Abstract // Namespace'inizi kontrol edin
{
    public interface IProgressService
    {
        Task<bool> UpdateVideoProgressAsync(
            string studentId,
            int videoId,
            int lastWatchedPositionSeconds,
            int timeOnPageDeltaSeconds, // Sadece sayfada kalma süresi deltası
            bool? isCompletedFromClient = null);

        Task<StudentVideoProgressViewModel?> GetVideoProgressAsync(string studentId, int videoId);
    }
}
