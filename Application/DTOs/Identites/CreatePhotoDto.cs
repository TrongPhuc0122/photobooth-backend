namespace Application.DTOs.Identites;
public class CreatePhotoDto
{
    public Guid BoothId { get; set; }
    // Hoa don cua phien chup: gom anh cuoi vao zip / QR cua ca phien
    public string InvoiceCode { get; set; } = string.Empty;
    public string Base64Image { get; set; } = string.Empty;
}