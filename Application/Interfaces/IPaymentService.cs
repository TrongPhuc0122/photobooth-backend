using Application.DTOs.Commons;
using Application.DTOs.Identites.Payment;
using Application.Interfaces.Commons;
using Domain.Entities;
using Shared.Results;

namespace Application.Interfaces;

public interface IPaymentService : IGenericService<Payment, PaymentDto, CreatePaymentDto, int>
{
    Task<ServiceResult<PaymentDto>> CreatePayment(CreatePaymentDto dto, Guid BoothId);
    Task<ServiceResult<PaymentDto>> CancelPayment(int paymentId, Guid boothId);
    ServiceResult<PagedResult<PaymentFEDto>> GetAll(PaymentQueryParameters parameters);
}