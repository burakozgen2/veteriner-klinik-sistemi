using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services.Interfaces;

public interface IVeterinerService
{
    Task<ServiceResult<List<VeterinerDto>>> VeterinerleriListeleAsync(string? uzmanlikAlani = null, int? hizmetId = null);
    Task<ServiceResult<VeterinerDto>> VeterinerGetirByIdAsync(int id);
    Task<ServiceResult<VeterinerDto>> VeterinerGetirByUserIdAsync(string applicationUserId);
    Task<ServiceResult<VeterinerDto>> VeterinerEkleAsync(VeterinerDto dto);
    Task<ServiceResult<VeterinerDto>> VeterinerGuncelleAsync(VeterinerDto dto);
    Task<ServiceResult<bool>> VeterinerSilAsync(int id);
    Task<ServiceResult<bool>> HizmetEsleAsync(int veterinerId, List<int> hizmetIdleri);

    Task<ServiceResult<List<VeterinerMusaitlikDto>>> MusaitlikleriGetirAsync(int veterinerId);
    Task<ServiceResult<VeterinerMusaitlikDto>> MusaitlikEkleAsync(VeterinerMusaitlikDto dto);
    Task<ServiceResult<bool>> MusaitlikSilAsync(int musaitlikId, int? beklenenVeterinerId = null);

    Task<ServiceResult<List<UygunSaatDto>>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null);
}
