using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities;

// Mot phien chup = mot hoa don. Gom anh cuoi (Photo), video (Video) va anh/clip goc (SessionFile)
// theo InvoiceCode. Khach chi nhan 1 QR (AccessToken) cho ca phien.
public class CaptureSession
{
    [Key]
    public int SessionId { get; set; }

    public Guid BoothId { get; set; }

    [MaxLength(50)]
    public string InvoiceCode { get; set; } = string.Empty;

    // Token 96 bit (16 ky tu base64url) trong QR / link web cua ca phien
    [MaxLength(16)]
    public string AccessToken { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(BoothId))]
    public virtual Booths? Booth { get; set; }

    public virtual ICollection<SessionFile> Files { get; set; } = new List<SessionFile>();
}
