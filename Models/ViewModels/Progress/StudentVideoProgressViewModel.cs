namespace EgitimPlatformu.Models.ViewModels.Progress
{
    public class StudentVideoProgressViewModel
    {
        public int VideoId { get; set; }
        public int LastWatchedPositionSeconds { get; set; }
        public double WatchPercentage { get; set; }
        public bool IsCompleted { get; set; }
        public int TimeSpentOnPageSeconds { get; set; } // ActiveWatchTimeSeconds -> TimeSpentOnPageSeconds
    }
}
