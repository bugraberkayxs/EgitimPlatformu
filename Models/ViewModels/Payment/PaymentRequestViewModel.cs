using EgitimPlatformu.Models.ViewModels.Course; // CheckoutViewModel için
using System.ComponentModel.DataAnnotations;

namespace EgitimPlatformu.Models.ViewModels.Payment
{
    public class PaymentRequestViewModel
    {
        [Required]
        public string StudentId { get; set; } = string.Empty;
        [Required]
        public int CourseId { get; set; }
        [Required]
        public decimal Amount { get; set; }
        public string CourseTitle { get; set; } = string.Empty;

        [Required]
        public CheckoutViewModel CheckoutDetails { get; set; } = new CheckoutViewModel();
    }
}
