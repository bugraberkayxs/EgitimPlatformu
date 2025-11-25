namespace EgitimPlatformu.Models.ViewModels
{
    public class PaymentResultViewModel
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? TransactionId { get; set; }
        public int? CourseId { get; set; } // Başarılı ödeme sonrası yönlendirme için
    }
}