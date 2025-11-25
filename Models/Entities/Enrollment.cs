using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPlatformu.Models.Entities
{
    public class Enrollment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;
        [ForeignKey("StudentId")]
        public virtual User? Student { get; set; }

        [Required]
        public int CourseId { get; set; }
        [ForeignKey("CourseId")]
        public virtual Course? Course { get; set; }

        public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;

        [Column(TypeName = "decimal(18,2)")]
        public decimal PurchasePrice { get; set; }

        [Range(0, 100)]
        public double CourseCompletionPercentage { get; set; } = 0.0;

        public bool IsCourseCompleted { get; set; } = false;

        public int TotalTimeSpentOnCourseSeconds { get; set; } = 0;

        public DateTime LastAccessedInCourse { get; set; } = DateTime.UtcNow;
    }
}
