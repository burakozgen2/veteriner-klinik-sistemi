using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.Enums;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IVeterinerService _veterinerService;
    private readonly IKlinikService _klinikService;
    private readonly IHayvanVeAsiService _hayvanVeAsiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RandevuController(
        IRandevuService randevuService,
        IVeterinerService veterinerService,
        IKlinikService klinikService,
        IHayvanVeAsiService hayvanVeAsiService,
        UserManager<ApplicationUser> userManager)
    {
        _randevuService = randevuService;
        _veterinerService = veterinerService;
        _klinikService = klinikService;
        _hayvanVeAsiService = hayvanVeAsiService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(RandevuDurumu? durum = null)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _randevuService.RandevulariListeleAsync(userId, roller, durum);
        if (!result.Basarili)
        {
            TempData["Error"] = result.Mesaj;
        }

        ViewBag.SeciliDurum = durum;
        return View(result.Veri ?? new List<RandevuDetayDto>());
    }

    [HttpGet]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Al()
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var vm = new RandevuAlViewModel
        {
            SecilenTarih = DateTime.Today
        };

        await DropdownlariDoldurAsync(vm, userId, roller);
        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "Uye")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await DropdownlariDoldurAsync(model, userId, roller);
            return View(model);
        }

        var baslangicZamani = model.SecilenTarih.Date + model.SecilenSaat;
        var dto = new RandevuOlusturDto
        {
            EvcilHayvanId = model.EvcilHayvanId,
            HizmetId = model.HizmetId,
            VeterinerId = model.VeterinerId,
            BaslangicZamani = baslangicZamani
        };

        var result = await _randevuService.RandevuOlusturAsync(dto, userId, roller);
        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            ModelState.AddModelError(string.Empty, result.Mesaj);
            await DropdownlariDoldurAsync(model, userId, roller);
            return View(model);
        }

        TempData["Success"] = result.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> GetUygunSaatler(int hizmetId, DateTime tarih, int? veterinerId)
    {
        var result = await _veterinerService.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);
        if (!result.Basarili)
        {
            return Json(new
            {
                basarili = false,
                mesaj = result.Mesaj,
                saatler = Array.Empty<object>()
            });
        }

        var slotlar = (result.Veri ?? new List<UygunSaatDto>()).Select(s => new
        {
            baslangic = s.BaslangicSaati.ToString(@"hh\:mm"),
            bitis = s.BitisSaati.ToString(@"hh\:mm"),
            deger = s.BaslangicSaati.ToString(@"hh\:mm\:ss"),
            veterinerId = s.VeterinerId,
            veterinerAdSoyad = s.VeterinerAdSoyad,
            uzmanlikAlani = s.UzmanlikAlani
        });

        return Json(new
        {
            basarili = true,
            mesaj = result.Mesaj,
            saatler = slotlar
        });
    }

    [HttpPost]
    [Authorize(Roles = "Uye")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _randevuService.RandevuIptalEtAsync(id, userId, roller);
        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
        }
        else
        {
            TempData["Success"] = result.Mesaj;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Veteriner,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _randevuService.RandevuOnaylaAsync(id, userId, roller);
        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
        }
        else
        {
            TempData["Success"] = result.Mesaj;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Veteriner,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? redNedeni = null)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _randevuService.RandevuReddetAsync(id, userId, roller, redNedeni);
        if (!result.Basarili)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
        }
        else
        {
            TempData["Success"] = result.Mesaj;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Veteriner,Admin")]
    public async Task<IActionResult> Tamamla(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _randevuService.RandevuDetayGetirAsync(id, userId, roller);
        if (!result.Basarili || result.Veri == null)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        if (result.Veri.Durum == RandevuDurumu.Reddedildi)
        {
            TempData["Error"] = "Reddedilmiş bir randevu tamamlanamaz.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new MuayeneNotuViewModel
        {
            RandevuId = result.Veri.Id,
            EvcilHayvanAdi = result.Veri.EvcilHayvanAdi,
            SahipAdSoyad = result.Veri.SahipAdSoyad,
            HizmetAdi = result.Veri.HizmetAdi,
            RandevuTarihi = result.Veri.BaslangicZamani,
            MuayeneNotu = result.Veri.MuayeneNotu ?? string.Empty
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "Veteriner,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(MuayeneNotuViewModel model)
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

        var result = await _randevuService.RandevuTamamlaAsync(model.RandevuId, model.MuayeneNotu, userId, roller);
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
        return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _randevuService.RandevuDetayGetirAsync(id, userId, roller);
        if (!result.Basarili || result.Veri == null)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Veri);
    }

    private async Task DropdownlariDoldurAsync(RandevuAlViewModel vm, string userId, IList<string> roller)
    {
        var hayvanResult = await _hayvanVeAsiService.HayvanlariGetirAsync(userId, roller);
        var hizmetResult = await _klinikService.HizmetleriGetirAsync();
        var vetResult = await _veterinerService.VeterinerleriListeleAsync();

        vm.Hayvanlar = hayvanResult.Veri ?? new List<EvcilHayvanDto>();
        vm.Hizmetler = hizmetResult.Veri ?? new List<HizmetDto>();
        vm.Veterinerler = vetResult.Veri ?? new List<VeterinerDto>();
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
