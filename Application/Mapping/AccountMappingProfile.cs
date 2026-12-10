using Application.DTOs.Identity;
using AutoMapper;
using Domain.Entities.Identity;

namespace Application.Mapping
{
    public class AccountMappingProfile : Profile
    {
        public AccountMappingProfile()
        {
            CreateMap<ApplicationUser, AccountDto>()
                .ForMember(dest => dest.Roles, opt => opt.Ignore());
            CreateMap<UpdateProfileDto, ApplicationUser>().ReverseMap();
            CreateMap<Permission, PermissionDto>().ReverseMap();
            CreateMap<ApplicationRole, RoleDto>()
                .ForMember(dest => dest.Permissions, opt => opt.Ignore())
                .ForMember(dest => dest.Accounts, opt => opt.Ignore());

            // Bổ sung so với mentor: RoleService cần ánh xạ này
            CreateMap<CreateRoleDto, ApplicationRole>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.RolePermissions, opt => opt.Ignore())
                .ForMember(dest => dest.UserRoles, opt => opt.Ignore());
        }
    }
}