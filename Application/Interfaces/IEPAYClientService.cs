using Application.DTOs.Identites.Payment;
using Shared.Results;

namespace Application.Interfaces;

public interface IEPAYClientService
{
    Task<ServiceResult<RegisterResDto>> RegisterAsync(CreateRegisterReqDto dto);
    Task<ServiceResult<MappingResDto>> MappingAsync(bool isMapping_map_id, string id);
    Task<ServiceResult<CancelDto>> CancelAsync(CreateCancelDto dto);
}