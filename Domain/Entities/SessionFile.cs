using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities;

// Anh / clip goc cua phien chup (cac shot), booth upload bang multipart
public class SessionFile
{
    [Key]
    public int SessionFileId { get; set; }

    public int SessionId { get; set; }

    // Ten file luu tren dia: {guid}{ext}, ngau nhien
    [MaxLength(64)]
    public string StoredName { get; set; } = string.Empty;

    // Thu tu booth gui len (dat ten file trong zip: shots/001.jpg ...)
    public int Order { get; set; }

    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(SessionId))]
    public virtual CaptureSession? Session { get; set; }
}
