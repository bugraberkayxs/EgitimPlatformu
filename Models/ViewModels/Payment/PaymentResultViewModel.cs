namespace EgitimPlatformu.Models.ViewModels.Payment
{
    public class PaymentResultViewModel
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? TransactionId { get; set; }
    }
}
