using EgitimPlatformu.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EgitimPlatformu.Data // Namespace'inizi kontrol edin
{
    public class AppDbContext : IdentityDbContext<User, IdentityRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseVideo> CourseVideos { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<StudentVideoProgress> StudentVideoProgresses { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Enrollment>()
                .HasOne(e => e.Student)
                .WithMany(u => u.EnrollmentsAsStudent)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Enrollment>()
                .HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Comment>()
                .HasOne(c => c.Course)
                .WithMany(co => co.Comments)
                .HasForeignKey(c => c.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Comment>()
                .HasMany(c => c.Replies)
                .WithOne(c => c.ParentComment)
                .HasForeignKey(c => c.ParentCommentId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            builder.Entity<CourseVideo>()
                .HasOne(cv => cv.Course)
                .WithMany(c => c.CourseVideos)
                .HasForeignKey(cv => cv.CourseId)
                .OnDelete(DeleteBehavior.Cascade); // Kurs silinince videoları da silinsin.

            builder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany(u => u.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // StudentVideoProgress İlişkileri
            builder.Entity<StudentVideoProgress>()
                .HasIndex(svp => new { svp.StudentId, svp.VideoId })
                .IsUnique();

            builder.Entity<StudentVideoProgress>()
                .HasOne(svp => svp.Student)
                .WithMany()
                .HasForeignKey(svp => svp.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StudentVideoProgress>()
                .HasOne(svp => svp.Video) // CourseVideo ile ilişki
                .WithMany() // CourseVideo'da StudentVideoProgresses koleksiyonu yok
                .HasForeignKey(svp => svp.VideoId)
                .OnDelete(DeleteBehavior.NoAction); // <<--- DEĞİŞİKLİK BURADA! Cascade yerine NoAction.
                                                    // Bu, bir CourseVideo silindiğinde StudentVideoProgress kayıtlarının
                                                    // veritabanı tarafından otomatik olarak silinmesini engeller.
                                                    // Bu, döngüyü kırmak için bir teşhis adımıdır.

            // StudentVideoProgress ile Course arasındaki doğrudan ilişki konfigürasyonu zaten kaldırılmıştı.
        }
    }
}
