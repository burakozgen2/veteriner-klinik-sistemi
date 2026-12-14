using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly IVeterinerService _veterinerService;

    public VeterinerlerApiController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    /// <summary>
    /// Tüm veteriner hekimleri opsiyonel uzmanlık veya hizmet filtresiyle listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVeterinerler([FromQuery] string? uzmanlik = null, [FromQuery] int? hizmetId = null)
    {
        var result = await _veterinerService.VeterinerleriListeleAsync(uzmanlik, hizmetId);
        return Ok(result.Veri ?? new List<VeterinerDto>());
    }

    /// <summary>
    /// Belirli bir hizmet ve tarih için uygun veterinerleri ve boş saat dilimlerini döndürür.
    /// </summary>
    [HttpGet("uygun-saatler")]
    [ProducesResponseType(typeof(List<UygunSaatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUygunSaatler(
        [FromQuery] int? hizmetId,
        [FromQuery] DateTime? tarih,
        [FromQuery] int? veterinerId = null)
    {
        if (!hizmetId.HasValue || hizmetId.Value <= 0)
        {
            return BadRequest(new { mesaj = "Geçerli bir 'hizmetId' parametresi zorunludur.", hataKodu = "GECERSIZ_PARAMETRE" });
        }

        if (!tarih.HasValue)
        {
            return BadRequest(new { mesaj = "Geçerli bir 'tarih' parametresi (YYYY-MM-DD) zorunludur.", hataKodu = "GECERSIZ_PARAMETRE" });
        }

        var result = await _veterinerService.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value, veterinerId);
        if (!result.Basarili)
        {
            return BadRequest(new { mesaj = result.Mesaj, hataKodu = result.HataKodu });
        }

        return Ok(result.Veri ?? new List<UygunSaatDto>());
    }
}
