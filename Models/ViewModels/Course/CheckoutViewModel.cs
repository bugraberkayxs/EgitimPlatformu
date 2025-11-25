using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Course
{
    public class CheckoutViewModel
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? CoverImageUrl { get; set; }

        [Required(ErrorMessage = "Kart sahibi adı zorunludur.")]
        [Display(Name = "Kart Sahibi Adı")]
        public string CardHolderName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kart numarası zorunludur.")]
        [CreditCard(ErrorMessage = "Geçerli bir kart numarası giriniz.")]
        [Display(Name = "Kart Numarası")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Son kullanma tarihi zorunludur.")]
        [RegularExpression(@"(0[1-9]|1[0-2])\/([0-9]{2})$", ErrorMessage = "Son kullanma tarihi AA/YY formatında olmalıdır (örn: 12/25).")]
        [Display(Name = "Son Kullanma Tarihi (AA/YY)")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV zorunludur.")]
        [RegularExpression(@"^[0-9]{3,4}$", ErrorMessage = "Geçerli bir CVV giriniz (3 veya 4 haneli).")]
        [Display(Name = "CVV")]
        public string Cvv { get; set; } = string.Empty;
    }
}
