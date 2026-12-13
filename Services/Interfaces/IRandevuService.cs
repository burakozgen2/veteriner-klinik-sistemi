using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Enums;

namespace VeterinerKlinikSistemi.Services.Interfaces;

public interface IRandevuService
{
    Task<ServiceResult<RandevuDetayDto>> RandevuOlusturAsync(RandevuOlusturDto dto, string userId, IEnumerable<string> roller);
    Task<ServiceResult<RandevuDetayDto>> RandevuOnaylaAsync(int randevuId, string userId, IEnumerable<string> roller);
    Task<ServiceResult<RandevuDetayDto>> RandevuReddetAsync(int randevuId, string userId, IEnumerable<string> roller, string? redNedeni = null);
    Task<ServiceResult<RandevuDetayDto>> RandevuIptalEtAsync(int randevuId, string userId, IEnumerable<string> roller);
    Task<ServiceResult<RandevuDetayDto>> RandevuTamamlaAsync(int randevuId, string? muayeneNotu, string userId, IEnumerable<string> roller);

    Task<ServiceResult<List<RandevuDetayDto>>> RandevulariListeleAsync(string userId, IEnumerable<string> roller, RandevuDurumu? durum = null);
    Task<ServiceResult<RandevuDetayDto>> RandevuDetayGetirAsync(int randevuId, string userId, IEnumerable<string> roller);
    Task<ServiceResult<List<HizmetCiroRaporDto>>> HizmetCiroRaporuGetirAsync(DateTime? baslangicTarihi = null, DateTime? bitisTarihi = null, bool sadeceTamamlananlar = true);
}
