using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers.Api;

[ApiController]
[Route("api/hayvanlar")]
[Authorize]
public class HayvanlarApiController : ControllerBase
{
    private readonly IHayvanVeAsiService _hayvanVeAsiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public HayvanlarApiController(
        IHayvanVeAsiService hayvanVeAsiService,
        UserManager<ApplicationUser> userManager)
    {
        _hayvanVeAsiService = hayvanVeAsiService;
        _userManager = userManager;
    }

    /// <summary>
    /// İlgili evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür (IDOR korumalı).
    /// </summary>
    [HttpGet("{id:int}/asi-takvimi")]
    [ProducesResponseType(typeof(AsiTakvimiRaporDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAsiTakvimi(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized();
        }

        var roller = await _userManager.GetRolesAsync(user);
        var result = await _hayvanVeAsiService.AsiTakvimiGetirAsync(user.Id, roller, id);

        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            if (result.HataKodu == "HAYVAN_BULUNAMADI")
            {
                return NotFound(new { mesaj = result.Mesaj, hataKodu = result.HataKodu });
            }

            return BadRequest(new { mesaj = result.Mesaj, hataKodu = result.HataKodu });
        }

        var rapor = result.Veri?.FirstOrDefault();
        if (rapor == null)
        {
            return NotFound(new { mesaj = "Evcil hayvan kaydı bulunamadı.", hataKodu = "HAYVAN_BULUNAMADI" });
        }

        return Ok(rapor);
    }
}
