using Microsoft.AspNetCore.Authorization;
using Shared;
using Shared.QueryParameter;

namespace Application.DTOs.Commons;

public class PaymentQueryParameters : BaseQueryParameters
{
    public PaymentStatus? Status { get; set; }
    public Guid? BoothId { get; set; }

}