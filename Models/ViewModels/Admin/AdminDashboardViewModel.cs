using EgitimPlatformu.Models.ViewModels.Course; // CourseViewModel için
using System.Collections.Generic;

namespace EgitimPlatformu.Models.ViewModels.Admin
{
    public class AdminDashboardViewModel
    {
        public int TotalCourses { get; set; }
        public int PublishedCourses { get; set; }
        public int PendingApprovalCourses { get; set; } // Onay bekleyen (yayınlanmış ama onaylanmamış)
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int TotalUsers => TotalStudents + TotalTeachers + 1; // +1 Admin için (veya tüm User tablosu sayılabilir)

        public List<CourseViewModel> RecentCourses { get; set; } = new List<CourseViewModel>();
        public List<CourseViewModel> CoursesAwaitingApproval { get; set; } = new List<CourseViewModel>();

        // Gelecekte eklenebilecek diğer istatistikler:
        // public decimal TotalSales { get; set; }
        // public int ActiveUsersToday { get; set; }
    }
}