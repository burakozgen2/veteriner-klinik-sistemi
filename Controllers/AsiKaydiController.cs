using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public class AsiKaydiController : Controller
{
    private readonly IHayvanVeAsiService _hayvanVeAsiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AsiKaydiController(
        IHayvanVeAsiService hayvanVeAsiService,
        UserManager<ApplicationUser> userManager)
    {
        _hayvanVeAsiService = hayvanVeAsiService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var hayvanResult = await _hayvanVeAsiService.HayvanGetirByIdAsync(hayvanId, userId, roller);
        if (!hayvanResult.Basarili || hayvanResult.Veri == null)
        {
            if (hayvanResult.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = hayvanResult.Mesaj;
            return RedirectToAction("Index", "EvcilHayvan");
        }

        var vm = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = hayvanResult.Veri.Id,
            EvcilHayvanAdi = hayvanResult.Veri.Ad,
            YapildigiTarih = DateTime.Today
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var dto = new AsiKaydiDto
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Notlar = model.Notlar?.Trim()
        };

        var result = await _hayvanVeAsiService.AsiKaydiEkleAsync(dto, userId, roller);
        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            ModelState.AddModelError(string.Empty, result.Mesaj);
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _hayvanVeAsiService.AsiKaydiGetirByIdAsync(id, userId, roller);
        if (!result.Basarili || result.Veri == null)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
            return RedirectToAction("Index", "EvcilHayvan");
        }

        var vm = new AsiKaydiFormViewModel
        {
            Id = result.Veri.Id,
            EvcilHayvanId = result.Veri.EvcilHayvanId,
            EvcilHayvanAdi = result.Veri.EvcilHayvanAdi ?? string.Empty,
            AsiAdi = result.Veri.AsiAdi,
            YapildigiTarih = result.Veri.YapildigiTarih,
            SonrakiDozTarihi = result.Veri.SonrakiDozTarihi,
            Notlar = result.Veri.Notlar
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(AsiKaydiFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var dto = new AsiKaydiDto
        {
            Id = model.Id,
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Notlar = model.Notlar?.Trim()
        };

        var result = await _hayvanVeAsiService.AsiKaydiGuncelleAsync(dto, userId, roller);
        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            ModelState.AddModelError(string.Empty, result.Mesaj);
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var kayitResult = await _hayvanVeAsiService.AsiKaydiGetirByIdAsync(id, userId, roller);
        if (!kayitResult.Basarili || kayitResult.Veri == null)
        {
            if (kayitResult.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = kayitResult.Mesaj;
            return RedirectToAction("Index", "EvcilHayvan");
        }

        int hayvanId = kayitResult.Veri.EvcilHayvanId;

        var silResult = await _hayvanVeAsiService.AsiKaydiSilAsync(id, userId, roller);
        if (!silResult.Basarili)
        {
            if (silResult.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = silResult.Mesaj;
        }
        else
        {
            TempData["Success"] = silResult.Mesaj;
        }

        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
    }

    private async Task<(string? UserId, IList<string> Roller)> KullaniciBilgisiGetirAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return (null, Array.Empty<string>());
        }

        var roller = await _userManager.GetRolesAsync(user);
        return (user.Id, roller);
    }
}
