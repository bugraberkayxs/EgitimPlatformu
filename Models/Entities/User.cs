using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.Entities
{
    public class User : IdentityUser // IdentityUser'dan kalıtım alıyoruz
    {
        [StringLength(100)]
        public string? FirstName { get; set; }

        [StringLength(100)]
        public string? LastName { get; set; }

        public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

        [StringLength(255)]
        public string? ProfilePictureUrl { get; set; } // Profil resmi URL'si

        // Navigation Properties (İlişkisel özellikler)

        // Bir öğretmen birden fazla kurs verebilir
        public virtual ICollection<Course>? CoursesAsTeacher { get; set; }

        // Bir öğrenci birden fazla kursa kayıt olabilir
        public virtual ICollection<Enrollment>? EnrollmentsAsStudent { get; set; }

        // Bir kullanıcı birden fazla yorum yapabilir
        public virtual ICollection<Comment>? Comments { get; set; }

        // Bir kullanıcı birden fazla mesaj gönderebilir
        public virtual ICollection<Message>? SentMessages { get; set; }

        // Bir kullanıcı birden fazla mesaj alabilir
        public virtual ICollection<Message>? ReceivedMessages { get; set; }

        public User()
        {
            CoursesAsTeacher = new HashSet<Course>();
            EnrollmentsAsStudent = new HashSet<Enrollment>();
            Comments = new HashSet<Comment>();
            SentMessages = new HashSet<Message>();
            ReceivedMessages = new HashSet<Message>();
        }
    }
}