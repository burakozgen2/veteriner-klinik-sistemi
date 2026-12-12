using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services.Interfaces;

public interface IHayvanVeAsiService
{
    Task<ServiceResult<List<EvcilHayvanDto>>> HayvanlariGetirAsync(string userId, IEnumerable<string> roller, string? hedefSahipId = null);
    Task<ServiceResult<EvcilHayvanDto>> HayvanGetirByIdAsync(int hayvanId, string userId, IEnumerable<string> roller);
    Task<ServiceResult<EvcilHayvanDto>> HayvanEkleAsync(EvcilHayvanDto dto, string userId, IEnumerable<string> roller);
    Task<ServiceResult<EvcilHayvanDto>> HayvanGuncelleAsync(EvcilHayvanDto dto, string userId, IEnumerable<string> roller);
    Task<ServiceResult<bool>> HayvanSilAsync(int hayvanId, string userId, IEnumerable<string> roller);

    Task<ServiceResult<List<AsiKaydiDto>>> AsiKayitlariniGetirAsync(int evcilHayvanId, string userId, IEnumerable<string> roller);
    Task<ServiceResult<AsiKaydiDto>> AsiKaydiGetirByIdAsync(int asiKaydiId, string userId, IEnumerable<string> roller);
    Task<ServiceResult<AsiKaydiDto>> AsiKaydiEkleAsync(AsiKaydiDto dto, string userId, IEnumerable<string> roller);
    Task<ServiceResult<AsiKaydiDto>> AsiKaydiGuncelleAsync(AsiKaydiDto dto, string userId, IEnumerable<string> roller);
    Task<ServiceResult<bool>> AsiKaydiSilAsync(int asiKaydiId, string userId, IEnumerable<string> roller);

    Task<ServiceResult<List<AsiTakvimiRaporDto>>> AsiTakvimiGetirAsync(string userId, IEnumerable<string> roller, int? evcilHayvanId = null);
}
