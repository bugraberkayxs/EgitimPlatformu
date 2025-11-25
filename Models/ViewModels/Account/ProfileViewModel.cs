using Microsoft.AspNetCore.Http; // IFormFile için
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Account
{
    public class ProfileViewModel
    {
        public string UserId { get; set; } = string.Empty; // Güncellenecek kullanıcının ID'si

        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Adınız")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Soyadınız")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta alanı zorunludur.")]
        [EmailAddress]
        [Display(Name = "E-posta Adresiniz")]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Telefon Numaranız (Opsiyonel)")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Mevcut Profil Resmi")]
        public string? ExistingProfilePictureUrl { get; set; }

        [Display(Name = "Yeni Profil Resmi Yükle")]
        public IFormFile? ProfilePictureFile { get; set; } // Yeni profil resmi yüklemek için
    }
}