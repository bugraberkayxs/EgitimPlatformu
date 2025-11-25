using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Course
{
    public class EditCourseViewModel
    {
        public int Id { get; set; } // Düzenlenecek kursun ID'si

        [Required(ErrorMessage = "Kurs başlığı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Kurs Başlığı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kurs açıklaması zorunludur.")]
        [StringLength(2000)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Kurs Açıklaması")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kurs fiyatı zorunludur.")]
        [Range(0, 100000)]
        [DataType(DataType.Currency)]
        [Display(Name = "Kurs Fiyatı (₺)")]
        public decimal Price { get; set; }

        [Display(Name = "Mevcut Kapak Resmi")]
        public string? ExistingCoverImageUrl { get; set; }

        [Display(Name = "Yeni Kapak Resmi Yükle (Değiştirmek İsterseniz)")]
        public IFormFile? CoverImageFile { get; set; }

        [Display(Name = "Yayınlansın mı?")]
        public bool IsPublished { get; set; } // Öğretmen kendi kursunu yayından çekebilir veya yayınlayabilir

        // IsApproved alanı admin tarafından yönetileceği için burada öğretmen tarafından değiştirilemez olmalı.
        // public bool IsApproved { get; set; }
    }
}