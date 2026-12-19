using Shared;

namespace Application.DTOs.Identites
{
    public class CreateInvoicesDto
    {
        public required decimal Price { get; set; }
        public string? VoucherCode { get; set; }
        public int Quantity { get; set; } = 1;
        public required PaymentMethodStatus PaymentMethod { get; set; }
        public int? PaymentId { get; set; }
    }
}