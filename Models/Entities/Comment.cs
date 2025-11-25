using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPlatformu.Models.Entities
{
    public class Comment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; } // Course tablosuna Foreign Key
        [ForeignKey("CourseId")]
        public virtual Course? Course { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty; // User tablosuna Foreign Key
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }

        [Required(ErrorMessage = "Yorum metni zorunludur.")]
        [StringLength(1000, ErrorMessage = "Yorum en fazla 1000 karakter olabilir.")]
        public string Text { get; set; } = string.Empty;

        public DateTime CommentDate { get; set; } = DateTime.UtcNow;

        public int? ParentCommentId { get; set; } // Cevap verilen yorumun Id'si (opsiyonel)
        [ForeignKey("ParentCommentId")]
        public virtual Comment? ParentComment { get; set; }

        public virtual ICollection<Comment> Replies { get; set; } // Bu yoruma verilen cevaplar

        public Comment()
        {
            Replies = new HashSet<Comment>();
        }
    }
}