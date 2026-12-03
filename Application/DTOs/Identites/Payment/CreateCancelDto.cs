namespace Application.DTOs.Identites.Payment;

public class CreateCancelDto
{
    public required string map_id { get; set; }
    public required string request_id { get; set; } 
    public required string account_no { get; set; }
}