using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "Admin")]
public class RaporlarApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RaporlarApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    /// <summary>
    /// Hizmet türüne göre tamamlanan/onaylanan randevu sayısı ve toplam ciro raporunu döndürür.
    /// </summary>
    [HttpGet("hizmet-ciro")]
    [ProducesResponseType(typeof(List<HizmetCiroRaporDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHizmetCiroRaporu([FromQuery] DateTime? baslangic = null, [FromQuery] DateTime? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
        {
            return BadRequest(new { mesaj = "Başlangıç tarihi bitiş tarihinden sonra olamaz.", hataKodu = "GECERSIZ_TARIH_ARALIGI" });
        }

        var result = await _randevuService.HizmetCiroRaporuGetirAsync(
            baslangic,
            bitis,
            sadeceTamamlananlar: false);

        return Ok(result.Veri ?? new List<HizmetCiroRaporDto>());
    }
}
