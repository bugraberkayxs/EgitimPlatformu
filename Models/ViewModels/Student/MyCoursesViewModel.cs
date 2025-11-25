using EgitimPlatformu.Models.ViewModels.Course; // CourseViewModel'i kullanmak için
using System.Collections.Generic;

namespace EgitimPlatformu.Models.ViewModels.Student
{
    public class MyCoursesViewModel
    {
        public IEnumerable<CourseViewModel> EnrolledCourses { get; set; } = new List<CourseViewModel>();
        // Sayfalama için ek özellikler eklenebilir
    }
}