using Microsoft.AspNetCore.Authorization;

namespace Application.Services.Identity
{
    public class PermissionRequirement : IAuthorizationRequirement
    {
        public string Permission { get; }

        // Booth da xac thuc HMAC duoc qua (chi cac quyen doc trong Permissions.BoothAllowed)
        public bool AllowBooth { get; }

        public PermissionRequirement(string permission, bool allowBooth = false)
        {
            Permission = permission;
            AllowBooth = allowBooth;
        }
    }
}
