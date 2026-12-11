using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Shared.Constants;
using System.Data;

namespace Infrastructure.Context
{
    public static class SeedData
    {
        public static readonly string AdminRoleId = "11111111-1111-1111-1111-111111111111";
        // Vai trò dưới Admin: vận hành booth, chỉ xem (Permissions.StaffDefaults)
        public static readonly string StaffRoleId = "22222222-2222-2222-2222-222222222222";

        public static void SeedPermission(ModelBuilder builder)
        {
            // Danh mục quyền lấy từ Shared/Constants/Permissions.cs (Id cố định)
            builder.Entity<Permission>().HasData(
                Permissions.All.Select(p => new Permission
                {
                    Id = p.Id,
                    Name = p.Name,
                    Resource = p.Name.Split('.')[0],
                    Module = p.Module,
                    Action = p.Name.Split('.')[1],
                    Description = p.Description
                }).ToArray()
            );

            // Seed Roles
            builder.Entity<ApplicationRole>().HasData(
                new ApplicationRole
                {
                    Id = AdminRoleId,
                    Name = "Admin",
                    NormalizedName = "ADMIN",
                    ConcurrencyStamp = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                    Description = "Full system access"
                },
                new ApplicationRole
                {
                    Id = StaffRoleId,
                    Name = "Staff",
                    NormalizedName = "STAFF",
                    ConcurrencyStamp = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                    Description = "Nhân viên vận hành booth: xem dữ liệu, xử lý lỗi booth"
                }
            );

            // Admin có mọi quyền; Staff có Permissions.StaffDefaults
            var idByName = Permissions.All.ToDictionary(p => p.Name, p => p.Id);
            builder.Entity<RolePermission>().HasData(
                Permissions.All.Select(p => new RolePermission { RoleId = AdminRoleId, PermissionId = p.Id })
                    .Concat(Permissions.StaffDefaults.Select(n => new RolePermission { RoleId = StaffRoleId, PermissionId = idByName[n] }))
                    .ToArray()
            );
        }
    }
}
