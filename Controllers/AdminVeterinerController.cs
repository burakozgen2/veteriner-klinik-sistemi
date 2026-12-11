using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminVeterinerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IKlinikService _klinikService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminVeterinerController(
        IVeterinerService veterinerService,
        IKlinikService klinikService,
        UserManager<ApplicationUser> userManager)
    {
        _veterinerService = veterinerService;
        _klinikService = klinikService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _veterinerService.VeterinerleriListeleAsync();
        if (!result.Basarili)
        {
            TempData["Error"] = result.Mesaj;
        }

        return View(result.Veri ?? new List<VeterinerDto>());
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var klinikResult = await _klinikService.KlinikGetirAsync();
        if (!klinikResult.Basarili || klinikResult.Veri == null)
        {
            TempData["Error"] = "Önce bir klinik tanımlanmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var hizmetResult = await _klinikService.HizmetleriGetirAsync(klinikResult.Veri.Id);

        var vm = new VeterinerEkleViewModel
        {
            KlinikId = klinikResult.Veri.Id,
            MevcutHizmetler = hizmetResult.Veri ?? new List<HizmetDto>()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerEkleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await HizmetListesiniDoldurAsync(model);
            return View(model);
        }

        var (ad, soyad) = AdSoyadAyir(model.AdSoyad);
        var email = model.Email.Trim();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Ad = ad,
            Soyad = soyad
        };

        var createUserResult = await _userManager.CreateAsync(user, model.Sifre);
        if (!createUserResult.Succeeded)
        {
            foreach (var error in createUserResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            await HizmetListesiniDoldurAsync(model);
            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Veteriner");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            await HizmetListesiniDoldurAsync(model);
            return View(model);
        }

        var veterinerDto = new VeterinerDto
        {
            ApplicationUserId = user.Id,
            KlinikId = model.KlinikId,
            AdSoyad = model.AdSoyad.Trim(),
            UzmanlikAlani = model.UzmanlikAlani.Trim(),
            HizmetIdleri = model.SecilenHizmetIdleri ?? new List<int>()
        };

        var vetResult = await _veterinerService.VeterinerEkleAsync(veterinerDto);
        if (!vetResult.Basarili)
        {
            await _userManager.DeleteAsync(user);
            ModelState.AddModelError(string.Empty, vetResult.Mesaj);
            await HizmetListesiniDoldurAsync(model);
            return View(model);
        }

        TempData["Success"] = $"{veterinerDto.AdSoyad} veteriner hekim olarak başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var vetResult = await _veterinerService.VeterinerGetirByIdAsync(id);
        if (!vetResult.Basarili || vetResult.Veri == null)
        {
            TempData["Error"] = vetResult.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        var hizmetResult = await _klinikService.HizmetleriGetirAsync(vetResult.Veri.KlinikId);

        var vm = new VeterinerDuzenleViewModel
        {
            Id = vetResult.Veri.Id,
            KlinikId = vetResult.Veri.KlinikId,
            AdSoyad = vetResult.Veri.AdSoyad,
            UzmanlikAlani = vetResult.Veri.UzmanlikAlani,
            SecilenHizmetIdleri = vetResult.Veri.HizmetIdleri,
            MevcutHizmetler = hizmetResult.Veri ?? new List<HizmetDto>()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(VeterinerDuzenleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var hizmetResult = await _klinikService.HizmetleriGetirAsync(model.KlinikId);
            model.MevcutHizmetler = hizmetResult.Veri ?? new List<HizmetDto>();
            return View(model);
        }

        var dto = new VeterinerDto
        {
            Id = model.Id,
            KlinikId = model.KlinikId,
            AdSoyad = model.AdSoyad.Trim(),
            UzmanlikAlani = model.UzmanlikAlani.Trim(),
            HizmetIdleri = model.SecilenHizmetIdleri ?? new List<int>()
        };

        var result = await _veterinerService.VeterinerGuncelleAsync(dto);
        if (!result.Basarili)
        {
            ModelState.AddModelError(string.Empty, result.Mesaj);
            var hizmetResult = await _klinikService.HizmetleriGetirAsync(model.KlinikId);
            model.MevcutHizmetler = hizmetResult.Veri ?? new List<HizmetDto>();
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var result = await _veterinerService.VeterinerSilAsync(id);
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

    [HttpGet]
    public async Task<IActionResult> MusaitlikYonet(int id)
    {
        var vetResult = await _veterinerService.VeterinerGetirByIdAsync(id);
        if (!vetResult.Basarili || vetResult.Veri == null)
        {
            TempData["Error"] = vetResult.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        var musaitlikResult = await _veterinerService.MusaitlikleriGetirAsync(id);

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
    public async Task<IActionResult> MusaitlikYonet(VeterinerMusaitlikViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await MusaitlikListesiniDoldurAsync(model);
            return View(model);
        }

        var dto = new VeterinerMusaitlikDto
        {
            VeterinerId = model.VeterinerId,
            Gun = model.Gun,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati
        };

        var result = await _veterinerService.MusaitlikEkleAsync(dto);
        if (!result.Basarili)
        {
            ModelState.AddModelError(string.Empty, result.Mesaj);
            await MusaitlikListesiniDoldurAsync(model);
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(MusaitlikYonet), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
    {
        var result = await _veterinerService.MusaitlikSilAsync(id);
        if (result.Basarili)
        {
            TempData["Success"] = result.Mesaj;
        }
        else
        {
            TempData["Error"] = result.Mesaj;
        }

        return RedirectToAction(nameof(MusaitlikYonet), new { id = veterinerId });
    }

    private async Task HizmetListesiniDoldurAsync(VeterinerEkleViewModel model)
    {
        var hizmetResult = await _klinikService.HizmetleriGetirAsync(model.KlinikId);
        model.MevcutHizmetler = hizmetResult.Veri ?? new List<HizmetDto>();
    }

    private async Task MusaitlikListesiniDoldurAsync(VeterinerMusaitlikViewModel model)
    {
        var vetResult = await _veterinerService.VeterinerGetirByIdAsync(model.VeterinerId);
        model.VeterinerAdSoyad = vetResult.Veri?.AdSoyad ?? model.VeterinerAdSoyad;

        var musaitlikResult = await _veterinerService.MusaitlikleriGetirAsync(model.VeterinerId);
        model.MevcutMusaitlikler = musaitlikResult.Veri ?? new List<VeterinerMusaitlikDto>();
    }

    private static (string Ad, string Soyad) AdSoyadAyir(string adSoyad)
    {
        var parcalar = adSoyad.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length == 0)
        {
            return ("Veteriner", "Hekim");
        }

        if (parcalar.Length == 1)
        {
            return (parcalar[0], "Hekim");
        }

        return (string.Join(' ', parcalar[..^1]), parcalar[^1]);
    }
}
