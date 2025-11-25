using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Progress;
using EgitimPlatformu.Services.Abstract;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Concrete
{
    public class ProgressService : IProgressService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ProgressService> _logger;

        public ProgressService(AppDbContext context, ILogger<ProgressService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> UpdateVideoProgressAsync(
            string studentId,
            int videoId,
            int lastWatchedPositionSecondsFromClient,
            int timeOnPageDeltaSeconds,
            bool? isCompletedFromClient = null)
        {
            if (string.IsNullOrEmpty(studentId) || videoId <= 0)
            {
                _logger.LogWarning("UpdateVideoProgressAsync: Invalid params. StudentId: {SId}, VideoId: {VId}", studentId, videoId);
                return false;
            }

            try
            {
                var video = await _context.CourseVideos
                                          .Include(v => v.Course)
                                          .FirstOrDefaultAsync(v => v.Id == videoId);

                if (video == null || video.Course == null)
                {
                    _logger.LogWarning("UpdateVideoProgressAsync: Video or course not found. VideoId: {VId}", videoId);
                    return false;
                }
                var courseId = video.CourseId;
                double videoDurationSeconds = video.Duration.TotalSeconds;

                var progress = await _context.StudentVideoProgresses
                                       .FirstOrDefaultAsync(p => p.StudentId == studentId && p.VideoId == videoId);

                bool isNewRecord = false;
                if (progress == null)
                {
                    isNewRecord = true;
                    progress = new StudentVideoProgress
                    {
                        StudentId = studentId,
                        VideoId = videoId,
                        FirstWatchedDate = DateTime.UtcNow,
                        PlayCount = 0,
                        LastWatchedPositionSeconds = 0,
                        TimeSpentOnPageSeconds = 0, // Başlangıçta 0
                        WatchPercentage = 0,
                        IsCompleted = false,
                        LastAccessDate = DateTime.UtcNow
                    };
                    _context.StudentVideoProgresses.Add(progress);
                }

                progress.TimeSpentOnPageSeconds += timeOnPageDeltaSeconds;
                progress.LastAccessDate = DateTime.UtcNow;

                bool wasPreviouslyCompleted = progress.IsCompleted;

                // Son kalınan yeri her zaman güncelle (kullanıcı geri de sarabilir)
                progress.LastWatchedPositionSeconds = lastWatchedPositionSecondsFromClient;

                // Eğer video daha önce tamamlanmamışsa, izlenme yüzdesini güncelle
                if (!wasPreviouslyCompleted)
                {
                    if (videoDurationSeconds > 0)
                    {
                        progress.WatchPercentage = Math.Min(100.0, Math.Round(((double)progress.LastWatchedPositionSeconds / videoDurationSeconds) * 100.0, 2));
                    }
                    else
                    {
                        progress.WatchPercentage = (progress.LastWatchedPositionSeconds > 0 || (isCompletedFromClient.HasValue && isCompletedFromClient.Value)) ? 100.0 : 0.0;
                    }
                }
                // Eğer video zaten tamamlanmışsa, WatchPercentage %100 olarak kalır.

                // Tamamlanma durumunu kontrol et
                if (!wasPreviouslyCompleted) // Sadece daha önce tamamlanmamışsa yeni tamamlanma durumunu değerlendir
                {
                    bool currentEventIndicatesCompletion = (isCompletedFromClient.HasValue && isCompletedFromClient.Value) ||
                                                           (videoDurationSeconds > 0 && progress.WatchPercentage >= 95.0) || // %95 izlenme eşiği
                                                           (videoDurationSeconds == 0 && progress.WatchPercentage == 100.0);
                    if (currentEventIndicatesCompletion)
                    {
                        progress.IsCompleted = true;
                        progress.WatchPercentage = 100.0;
                        if (videoDurationSeconds > 0) progress.LastWatchedPositionSeconds = (int)videoDurationSeconds;
                        progress.PlayCount++; // İlk tamamlamada PlayCount artır
                    }
                }
                // Eğer video daha önce tamamlanmışsa ve istemciden 'bitti' bilgisi gelirse (tekrar izleyip bitirdi), PlayCount artırılabilir.
                else if (wasPreviouslyCompleted && isCompletedFromClient.HasValue && isCompletedFromClient.Value)
                {
                    // Bu, tamamlanmış bir videonun tekrar sonuna kadar izlendiği anlamına gelir.
                    // İsteğe bağlı: progress.PlayCount++; // Her bitirişte artırmak isterseniz.
                    // Şimdilik PlayCount sadece ilk tamamlamada artıyor.
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Video progress updated for S:{SId}, V:{VId}. Pos:{Pos}s, PageΔ:{PDel}s, %:{Perc}, Comp:{Cmp}, Plays:{PC}",
                    studentId, videoId, progress.LastWatchedPositionSeconds, timeOnPageDeltaSeconds, progress.WatchPercentage, progress.IsCompleted, progress.PlayCount);

                await UpdateOverallCourseProgressAsync(studentId, courseId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating video progress for S:{SId}, V:{VId}", studentId, videoId);
                return false;
            }
        }

        public async Task<StudentVideoProgressViewModel?> GetVideoProgressAsync(string studentId, int videoId)
        {
            var progress = await _context.StudentVideoProgresses
                                   .AsNoTracking()
                                   .FirstOrDefaultAsync(p => p.StudentId == studentId && p.VideoId == videoId);
            if (progress == null)
            {
                return new StudentVideoProgressViewModel
                { VideoId = videoId, LastWatchedPositionSeconds = 0, WatchPercentage = 0, IsCompleted = false, TimeSpentOnPageSeconds = 0 };
            }
            return new StudentVideoProgressViewModel
            {
                VideoId = progress.VideoId,
                LastWatchedPositionSeconds = progress.LastWatchedPositionSeconds,
                WatchPercentage = progress.WatchPercentage,
                IsCompleted = progress.IsCompleted,
                TimeSpentOnPageSeconds = progress.TimeSpentOnPageSeconds
            };
        }

        private async Task UpdateOverallCourseProgressAsync(string studentId, int courseId)
        {
            var enrollment = await _context.Enrollments
                                     .Include(e => e.Course)
                                        .ThenInclude(c => c!.CourseVideos)
                                     .FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseId == courseId);

            if (enrollment == null || enrollment.Course == null) return;

            var courseVideos = enrollment.Course.CourseVideos;
            if (!courseVideos.Any())
            {
                enrollment.CourseCompletionPercentage = 100;
                enrollment.IsCourseCompleted = true;
            }
            else
            {
                var courseVideoIds = courseVideos.Select(cv => cv.Id).ToList();
                var videoProgresses = await _context.StudentVideoProgresses
                                                .Where(p => p.StudentId == studentId && courseVideoIds.Contains(p.VideoId))
                                                .ToListAsync();
                if (videoProgresses.Any())
                {
                    int completedVideosCount = videoProgresses.Count(vp => vp.IsCompleted);
                    enrollment.CourseCompletionPercentage = Math.Round(((double)completedVideosCount / courseVideoIds.Count) * 100.0, 2);
                    enrollment.IsCourseCompleted = (completedVideosCount == courseVideoIds.Count && courseVideoIds.Count > 0);
                }
                else
                {
                    enrollment.CourseCompletionPercentage = 0;
                    enrollment.IsCourseCompleted = false;
                }
                enrollment.TotalTimeSpentOnCourseSeconds = videoProgresses.Sum(p => p.TimeSpentOnPageSeconds);
            }
            enrollment.LastAccessedInCourse = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Overall course progress updated for S:{SId}, C:{CId}. %:{Perc}%, CourseCompleted:{IsDone}, TotalTimeOnPage:{Time}s",
               studentId, courseId, enrollment.CourseCompletionPercentage, enrollment.IsCourseCompleted, enrollment.TotalTimeSpentOnCourseSeconds);
        }
    }
}
