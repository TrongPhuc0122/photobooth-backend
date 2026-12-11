namespace Application.DTOs.Identity
{
    public class AccountDto
    {
        public string Id { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string UserName { get; set; } = null!;
        public string? Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public IEnumerable<RoleDto>? Roles { get; set; }
    }
}
