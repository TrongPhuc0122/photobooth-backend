using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities;

public class BoothHardware
{
    [Key]
    public int BoothHardwareId { get; set; }
    public Guid  BoothId { get; set; }

    [MaxLength(12)]   // PTBCAMERA  + 3 chữ số
    public string CameraCode { get; set; } = null!;

    [MaxLength(13)]   // PTBNETWORK + 3 chữ số
    public string NetworkCode { get; set; } = null!;

    [MaxLength(9)]    // PTBAPI     + 3 chữ số
    public string ApiCode { get; set; } = null!;

    [MaxLength(13)]   // PTBPRINTER + 3 chữ số
    public string PrinterCode { get; set; } = null!;

    [MaxLength(13)]   // PTBVOUCHER + 3 chữ số
    public string VoucherCode { get; set; } = null!;

    [MaxLength(11)]   // PTBPHOTO   + 3 chữ số
    public string PhotoCode { get; set; } = null!;

    [MaxLength(11)]   // PTBVIDEO   + 3 chữ số
    public string VideoCode { get; set; } = null!;

    [MaxLength(12)]   // PTBUPLOAD  + 3 chữ số
    public string UploadCode { get; set; } = null!;

    [MaxLength(13)]   // PTBINVOICE + 3 chữ số
    public string InvoiceCode { get; set; } = null!;

    [MaxLength(12)]   // PTBSYSTEM  + 3 chữ số
    public string SystemCode { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Booths Booth { get; set; } = null!;
}