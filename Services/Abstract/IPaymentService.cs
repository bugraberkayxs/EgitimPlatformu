using EgitimPlatformu.Models.ViewModels.Payment;
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Abstract
{
    public interface IPaymentService
    {
        Task<PaymentResultViewModel> ProcessPaymentAsync(PaymentRequestViewModel paymentRequest);
    }
}
