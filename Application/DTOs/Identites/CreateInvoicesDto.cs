using Shared;

namespace Application.DTOs.Identites
{
    public class CreateInvoicesDto
    {
        public required decimal Price { get; set; }
        public string? VoucherCode { get; set; }
        public int Quantity { get; set; }
        public required PaymentMethodStatus PaymentMethod { get; set; }
        // Banking: PaymentId booth nhận được khi tạo payment / qua WebSocket PaymentPaid.
        // Không gửi thì hóa đơn vẫn được tạo nhưng FlowStatus = false (không tính doanh thu).
        public int? PaymentId { get; set; }
    }
}