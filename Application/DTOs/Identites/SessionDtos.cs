namespace Application.DTOs.Identites;

// Link + QR cua ca phien chup tra ve cho booth
public class SessionLinkDto
{
    public string URL { get; set; } = string.Empty;
    public string QRCode { get; set; } = string.Empty;
}

// Trang web cua khach (GET api/Session/share/{token}): duong dan tuong doi toi API
public class SessionShareDto
{
    public DateTime CreatedAt { get; set; }
    // Anh cuoi (anh in)
    public List<string> Photos { get; set; } = new();
    public string? Video { get; set; }
    // Anh / clip goc
    public List<SessionFileDto> Files { get; set; } = new();
    public string Zip { get; set; } = string.Empty;
}

public class SessionFileDto
{
    public int Id { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Url { get; set; } = string.Empty;
}

public record SharedFileDto(string FullPath, string ContentType);

public record SessionZipEntry(string EntryName, string FullPath);

public class SessionZipDto
{
    public string FileName { get; set; } = string.Empty;
    public List<SessionZipEntry> Entries { get; set; } = new();
}
