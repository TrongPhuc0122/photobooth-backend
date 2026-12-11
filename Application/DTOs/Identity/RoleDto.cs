namespace Application.DTOs.Identity
{
    public class CreateRoleDto
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public List<int> PermissionIds { get; set; } = null!;
        public List<string> AccountIds { get; set; } = null!;
    }
    public class RoleDto
    {
        public string Id { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public IEnumerable<PermissionDto>? Permissions { get; set; }
        public IEnumerable<AccountDto>? Accounts { get; set; }
    }
}
