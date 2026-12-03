using Application.DTOs.Identites.Payment;
using Shared.Results;

namespace Application.Interfaces;

public interface IPaymentNotificationService
{
    Task<ServiceResult<PaymentNotifyDto>> EPAY_Request(CreatePaymentNotifyDto dto);
}