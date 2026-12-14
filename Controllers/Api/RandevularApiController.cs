using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RandevularApiController(
        IRandevuService randevuService,
        UserManager<ApplicationUser> userManager)
    {
        _randevuService = randevuService;
        _userManager = userManager;
    }

    /// <summary>
    /// Tekil randevu detayını döndürür (IDOR korumalı).
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDetayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetay(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized();
        }

        var roller = await _userManager.GetRolesAsync(user);
        var result = await _randevuService.RandevuDetayGetirAsync(id, user.Id, roller);

        if (!result.Basarili || result.Veri == null)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            if (result.HataKodu == "RANDEVU_BULUNAMADI")
            {
                return NotFound(new { mesaj = result.Mesaj, hataKodu = result.HataKodu });
            }

            return BadRequest(new { mesaj = result.Mesaj, hataKodu = result.HataKodu });
        }

        return Ok(result.Veri);
    }

    /// <summary>
    /// Yeni randevu oluşturur; çakışma veya müsaitlik dışı durumda 400 Bad Request döndürür.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RandevuDetayDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Olustur([FromBody] RandevuOlusturDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized();
        }

        var roller = await _userManager.GetRolesAsync(user);
        var result = await _randevuService.RandevuOlusturAsync(dto, user.Id, roller);

        if (!result.Basarili || result.Veri == null)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            return BadRequest(new { mesaj = result.Mesaj, hataKodu = result.HataKodu });
        }

        return CreatedAtAction(nameof(GetDetay), new { id = result.Veri.Id }, result.Veri);
    }
}
