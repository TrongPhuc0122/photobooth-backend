using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public class Photo
    {
        [Key]
        public int PhotoId{ get; set; }
        public Guid BoothId{ get; set; }
        public int? FrameId { get; set; }
        // Hoa don cua phien chup: noi anh cuoi voi CaptureSession / Video. Null voi anh cu.
        [MaxLength(50)]
        public string? InvoiceCode { get; set; }
        public string ImageUrl{ get; set; } = string.Empty;
        public string QRCode { get; set; } = string.Empty;
        // Token 96 bit (16 ky tu base64url) trong link/QR cho khach tai anh khong can dang nhap.
        // Null voi anh tao truoc khi co token (cac anh nay van dung link /images/{guid}.png cu).
        [MaxLength(16)]
        public string? AccessToken { get; set; }
        public int PrintCount{ get; set; }
        public DateTime CreatedAt{ get; set; } = DateTime.UtcNow;

        [ForeignKey("BoothId")]
        public virtual Booths? Booths   { get; set; }
    }
}