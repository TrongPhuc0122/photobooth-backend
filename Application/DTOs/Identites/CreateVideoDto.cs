namespace Application.DTOs.Identites;

public class CreateVideoDto
{
    // Lay tu token booth da xac thuc; gui kem thi phai khop
    public Guid BoothId { get; set; }
    public required string InvoiceCode { get; set; }
}