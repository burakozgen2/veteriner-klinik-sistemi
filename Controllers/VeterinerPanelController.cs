using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize(Roles = "Veteriner")]
public class VeterinerPanelController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerPanelController(
        IVeterinerService veterinerService,
        UserManager<ApplicationUser> userManager)
    {
        _veterinerService = veterinerService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Musaitliklerim()
    {
        var vetResult = await GirisYapanVeterineriGetirAsync();
        if (!vetResult.Basarili || vetResult.Veri == null)
        {
            TempData["Error"] = vetResult.Mesaj;
            return View(new VeterinerMusaitlikViewModel());
        }

        var musaitlikResult = await _veterinerService.MusaitlikleriGetirAsync(vetResult.Veri.Id);

        var vm = new VeterinerMusaitlikViewModel
        {
            VeterinerId = vetResult.Veri.Id,
            VeterinerAdSoyad = vetResult.Veri.AdSoyad,
            MevcutMusaitlikler = musaitlikResult.Veri ?? new List<VeterinerMusaitlikDto>()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Musaitliklerim(VeterinerMusaitlikViewModel model)
    {
        var vetResult = await GirisYapanVeterineriGetirAsync();
        if (!vetResult.Basarili || vetResult.Veri == null)
        {
            TempData["Error"] = vetResult.Mesaj;
            return RedirectToAction("Index", "Home");
        }

        // Sahiplik güvenliği: VeterinerId her zaman oturumdaki kullanıcıdan alınır
        model.VeterinerId = vetResult.Veri.Id;
        model.VeterinerAdSoyad = vetResult.Veri.AdSoyad;

        if (!ModelState.IsValid)
        {
            var mevcut = await _veterinerService.MusaitlikleriGetirAsync(vetResult.Veri.Id);
            model.MevcutMusaitlikler = mevcut.Veri ?? new List<VeterinerMusaitlikDto>();
            return View(model);
        }

        var dto = new VeterinerMusaitlikDto
        {
            VeterinerId = vetResult.Veri.Id,
            Gun = model.Gun,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati
        };

        var result = await _veterinerService.MusaitlikEkleAsync(dto);
        if (!result.Basarili)
        {
            ModelState.AddModelError(string.Empty, result.Mesaj);
            var mevcut = await _veterinerService.MusaitlikleriGetirAsync(vetResult.Veri.Id);
            model.MevcutMusaitlikler = mevcut.Veri ?? new List<VeterinerMusaitlikDto>();
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(Musaitliklerim));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var vetResult = await GirisYapanVeterineriGetirAsync();
        if (!vetResult.Basarili || vetResult.Veri == null)
        {
            TempData["Error"] = vetResult.Mesaj;
            return RedirectToAction(nameof(Musaitliklerim));
        }

        var result = await _veterinerService.MusaitlikSilAsync(id, beklenenVeterinerId: vetResult.Veri.Id);
        if (result.Basarili)
        {
            TempData["Success"] = result.Mesaj;
        }
        else
        {
            TempData["Error"] = result.Mesaj;
        }

        return RedirectToAction(nameof(Musaitliklerim));
    }

    private async Task<ServiceResult<VeterinerDto>> GirisYapanVeterineriGetirAsync()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<VeterinerDto>.Fail("Kullanıcı oturumu bulunamadı.", "YETKISIZ_ERISIM");
        }

        return await _veterinerService.VeterinerGetirByUserIdAsync(userId);
    }
}
