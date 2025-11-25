using EgitimPlatformu.Data;
using EgitimPlatformu.Models.ViewModels.Payment;
using EgitimPlatformu.Services.Abstract;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Concrete
{
    public class FakePaymentService : IPaymentService
    {
        private readonly ILogger<FakePaymentService> _logger;
        // AppDbContext burada gerekli değil, çünkü enrollment işlemini Controller'da yapıyoruz.

        public FakePaymentService(ILogger<FakePaymentService> logger)
        {
            _logger = logger;
        }

        public async Task<PaymentResultViewModel> ProcessPaymentAsync(PaymentRequestViewModel paymentRequest)
        {
            _logger.LogInformation("Fake payment process started for CourseId: {CourseId}, StudentId: {StudentId}, Amount: {Amount}",
                paymentRequest.CourseId, paymentRequest.StudentId, paymentRequest.Amount);

            // Gerçek bir ödeme ağ geçidi entegrasyonu burada olurdu.
            // Şimdilik her zaman başarılı bir ödeme simüle ediyoruz.
            await Task.Delay(200); // Küçük bir gecikme simülasyonu

            _logger.LogInformation("Fake payment successful for CourseId: {CourseId}, StudentId: {StudentId}",
                paymentRequest.CourseId, paymentRequest.StudentId);

            return new PaymentResultViewModel
            {
                Success = true,
                Message = "Ödeme başarıyla alındı (Simülasyon).",
                TransactionId = Guid.NewGuid().ToString() // Rastgele bir işlem ID'si
            };
        }
    }
}
