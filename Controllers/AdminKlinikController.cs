using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminKlinikController : Controller
{
    private readonly IKlinikService _klinikService;

    public AdminKlinikController(IKlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var klinikResult = await _klinikService.KlinikGetirAsync();
        if (!klinikResult.Basarili || klinikResult.Veri == null)
        {
            TempData["Error"] = klinikResult.Mesaj;
            return View(new AdminKlinikIndexViewModel());
        }

        var hizmetResult = await _klinikService.HizmetleriGetirAsync(klinikResult.Veri.Id);

        var vm = new AdminKlinikIndexViewModel
        {
            Klinik = new KlinikViewModel
            {
                Id = klinikResult.Veri.Id,
                Ad = klinikResult.Veri.Ad,
                Adres = klinikResult.Veri.Adres,
                Telefon = klinikResult.Veri.Telefon,
                AcilisSaati = klinikResult.Veri.AcilisSaati,
                KapanisSaati = klinikResult.Veri.KapanisSaati
            },
            Hizmetler = hizmetResult.Veri ?? new()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikGuncelle(AdminKlinikIndexViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var hizmetResult = await _klinikService.HizmetleriGetirAsync(model.Klinik.Id);
            model.Hizmetler = hizmetResult.Veri ?? new();
            return View("Index", model);
        }

        var dto = new KlinikDto
        {
            Id = model.Klinik.Id,
            Ad = model.Klinik.Ad,
            Adres = model.Klinik.Adres,
            Telefon = model.Klinik.Telefon,
            AcilisSaati = model.Klinik.AcilisSaati,
            KapanisSaati = model.Klinik.KapanisSaati
        };

        var result = await _klinikService.KlinikGuncelleAsync(dto);
        if (!result.Basarili)
        {
            ModelState.AddModelError(string.Empty, result.Mesaj);
            var hizmetResult = await _klinikService.HizmetleriGetirAsync(model.Klinik.Id);
            model.Hizmetler = hizmetResult.Veri ?? new();
            return View("Index", model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> HizmetEkle()
    {
        var klinikResult = await _klinikService.KlinikGetirAsync();
        if (!klinikResult.Basarili || klinikResult.Veri == null)
        {
            TempData["Error"] = "Önce bir klinik tanımlanmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new HizmetViewModel
        {
            KlinikId = klinikResult.Veri.Id,
            KlinikAdi = klinikResult.Veri.Ad,
            SureDakika = 30
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetEkle(HizmetViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new HizmetDto
        {
            KlinikId = model.KlinikId,
            Ad = model.Ad,
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret
        };

        var result = await _klinikService.HizmetEkleAsync(dto);
        if (!result.Basarili)
        {
            ModelState.AddModelError(string.Empty, result.Mesaj);
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> HizmetDuzenle(int id)
    {
        var result = await _klinikService.HizmetGetirByIdAsync(id);
        if (!result.Basarili || result.Veri == null)
        {
            TempData["Error"] = result.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        var vm = new HizmetViewModel
        {
            Id = result.Veri.Id,
            KlinikId = result.Veri.KlinikId,
            KlinikAdi = result.Veri.KlinikAdi,
            Ad = result.Veri.Ad,
            Aciklama = result.Veri.Aciklama,
            SureDakika = result.Veri.SureDakika,
            Ucret = result.Veri.Ucret
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetDuzenle(HizmetViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new HizmetDto
        {
            Id = model.Id,
            KlinikId = model.KlinikId,
            Ad = model.Ad,
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret
        };

        var result = await _klinikService.HizmetGuncelleAsync(dto);
        if (!result.Basarili)
        {
            ModelState.AddModelError(string.Empty, result.Mesaj);
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetSil(int id)
    {
        var result = await _klinikService.HizmetSilAsync(id);
        if (result.Basarili)
        {
            TempData["Success"] = result.Mesaj;
        }
        else
        {
            TempData["Error"] = result.Mesaj;
        }

        return RedirectToAction(nameof(Index));
    }
}
