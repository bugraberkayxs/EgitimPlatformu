using Microsoft.AspNetCore.Http; // IFormFile için
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Course
{
    public class CreateCourseViewModel
    {
        [Required(ErrorMessage = "Kurs başlığı zorunludur.")]
        [StringLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
        [Display(Name = "Kurs Başlığı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kurs açıklaması zorunludur.")]
        [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Kurs Açıklaması")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kurs fiyatı zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Fiyat 0 ile 100.000 arasında olmalıdır.")]
        [DataType(DataType.Currency)]
        [Display(Name = "Kurs Fiyatı (₺)")]
        public decimal Price { get; set; }

        [Display(Name = "Kapak Resmi")]
        public IFormFile? CoverImageFile { get; set; } // Kapak resmi yüklemek için

        // Bu alan servis tarafından set edilecek, formda gösterilmesine gerek yok.
        public string? CoverImageUrl { get; set; }
    }
}