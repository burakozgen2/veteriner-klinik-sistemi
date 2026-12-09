using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services.Interfaces;

public interface IKlinikService
{
    Task<ServiceResult<KlinikDto>> KlinikGetirAsync(int? klinikId = null);
    Task<ServiceResult<List<KlinikDto>>> TumKlinikleriGetirAsync();
    Task<ServiceResult<KlinikDto>> KlinikGuncelleAsync(KlinikDto dto);

    Task<ServiceResult<List<HizmetDto>>> HizmetleriGetirAsync(int? klinikId = null);
    Task<ServiceResult<HizmetDto>> HizmetGetirByIdAsync(int id);
    Task<ServiceResult<HizmetDto>> HizmetEkleAsync(HizmetDto dto);
    Task<ServiceResult<HizmetDto>> HizmetGuncelleAsync(HizmetDto dto);
    Task<ServiceResult<bool>> HizmetSilAsync(int id);
}
