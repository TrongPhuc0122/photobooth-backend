using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Domain.Entities.Commons;
using Shared;

namespace Domain.Entities;

public class Frame : BaseEntity
{
    [Key]
    public int FrameId { get; set; }
    public string? BranchCode { get; set; }
    public string? Branchname { get; set; } = string.Empty;
    public required string FrameName { get; set; } = string.Empty;
    
    public required string Subject { get; set; } = string.Empty;
    public required string Background { get; set; } = string.Empty;
    public required string Overlay { get; set; } = string.Empty;
    public string Base64Subject { get; set; } = string.Empty;
    public string Base64Background { get; set; } = string.Empty;
    public string Base64Overlay { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdateAt {get; set; }

    [ForeignKey("BranchId")]
    public virtual Branch? Branch { get; set; }
    public ICollection<TopicsFrames> TopicsFrames { get; set; } = new List<TopicsFrames>();
}