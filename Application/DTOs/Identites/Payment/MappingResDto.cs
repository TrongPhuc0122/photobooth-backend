using System.Security;

namespace Application.DTOs.Identites.Payment;

public class MappingResDto
{
    public string response_code { get; set; } = string.Empty;
    public string message { get; set; } = string.Empty;
    public string account_no { get; set; } = string.Empty;
    public string account_name { get; set; } = string.Empty;
    public string bank_code { get; set; } = string.Empty;
    public string bank_name { get; set; } = string.Empty;
    public string map_id { get; set; } = string.Empty;
    
}