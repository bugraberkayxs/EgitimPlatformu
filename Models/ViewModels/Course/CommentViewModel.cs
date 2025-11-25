using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Course
{
    public class CommentViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Yorum metni boş olamaz.")]
        [StringLength(1000, ErrorMessage = "Yorumunuz en fazla 1000 karakter olabilir.")]
        public string Text { get; set; } = string.Empty;

        public DateTime CommentDate { get; set; }
        public string UserFullName { get; set; } = string.Empty;
        public string? UserProfilePictureUrl { get; set; }
        public string UserId { get; set; } = string.Empty;

        public int CourseId { get; set; }
        public int? ParentCommentId { get; set; }

        public List<CommentViewModel> Replies { get; set; } = new List<CommentViewModel>();
    }
}
