using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public class EvcilHayvanController : Controller
{
    private const long MaxDosyaBoyutu = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly IHayvanVeAsiService _hayvanVeAsiService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanController(
        IHayvanVeAsiService hayvanVeAsiService,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _hayvanVeAsiService = hayvanVeAsiService;
        _userManager = userManager;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _hayvanVeAsiService.HayvanlariGetirAsync(userId, roller);
        if (!result.Basarili)
        {
            TempData["Error"] = result.Mesaj;
        }

        return View(result.Veri ?? new List<EvcilHayvanDto>());
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var hayvanResult = await _hayvanVeAsiService.HayvanGetirByIdAsync(id, userId, roller);
        if (!hayvanResult.Basarili || hayvanResult.Veri == null)
        {
            if (hayvanResult.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = hayvanResult.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        var takvimResult = await _hayvanVeAsiService.AsiTakvimiGetirAsync(userId, roller, id);
        if (!takvimResult.Basarili)
        {
            if (takvimResult.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = takvimResult.Mesaj;
        }

        var vm = new EvcilHayvanDetayViewModel
        {
            Hayvan = hayvanResult.Veri,
            AsiTakvimi = takvimResult.Veri?.FirstOrDefault() ?? new AsiTakvimiRaporDto
            {
                EvcilHayvanId = hayvanResult.Veri.Id,
                EvcilHayvanAdi = hayvanResult.Veri.Ad,
                Tur = hayvanResult.Veri.Tur
            }
        };

        return View(vm);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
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

        var (yuklemeBasarili, fotografUrl, yuklemeHata) = await FotografKaydetAsync(model.FotografDosyasi);
        if (!yuklemeBasarili)
        {
            ModelState.AddModelError(nameof(model.FotografDosyasi), yuklemeHata!);
            return View(model);
        }

        var dto = new EvcilHayvanDto
        {
            SahipId = userId,
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk?.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografUrl = fotografUrl
        };

        var result = await _hayvanVeAsiService.HayvanEkleAsync(dto, userId, roller);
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
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var (userId, roller) = await KullaniciBilgisiGetirAsync();
        if (userId == null)
        {
            return Challenge();
        }

        var result = await _hayvanVeAsiService.HayvanGetirByIdAsync(id, userId, roller);
        if (!result.Basarili || result.Veri == null)
        {
            if (result.HataKodu == "YETKISIZ_ERISIM")
            {
                return Forbid();
            }

            TempData["Error"] = result.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        var vm = new EvcilHayvanFormViewModel
        {
            Id = result.Veri.Id,
            Ad = result.Veri.Ad,
            Tur = result.Veri.Tur,
            Irk = result.Veri.Irk,
            DogumTarihi = result.Veri.DogumTarihi,
            Kilo = result.Veri.Kilo,
            MevcutFotografUrl = result.Veri.FotografUrl
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(EvcilHayvanFormViewModel model)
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

        string? fotografUrl = model.MevcutFotografUrl;
        if (model.FotografDosyasi != null && model.FotografDosyasi.Length > 0)
        {
            var (yuklemeBasarili, yeniUrl, yuklemeHata) = await FotografKaydetAsync(model.FotografDosyasi);
            if (!yuklemeBasarili)
            {
                ModelState.AddModelError(nameof(model.FotografDosyasi), yuklemeHata!);
                return View(model);
            }

            fotografUrl = yeniUrl;
        }

        var dto = new EvcilHayvanDto
        {
            Id = model.Id,
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk?.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografUrl = fotografUrl
        };

        var result = await _hayvanVeAsiService.HayvanGuncelleAsync(dto, userId, roller);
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
        return RedirectToAction(nameof(Detay), new { id = model.Id });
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

        var result = await _hayvanVeAsiService.HayvanSilAsync(id, userId, roller);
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

    private async Task<(bool Basarili, string? Yol, string? Hata)> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
        {
            return (true, null, null);
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            return (false, null, "Yalnızca .jpg, .jpeg, .png veya .webp formatında fotoğraf yükleyebilirsiniz.");
        }

        if (dosya.Length > MaxDosyaBoyutu)
        {
            return (false, null, "Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        var klasorYolu = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(klasorYolu);

        var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
        var tamYol = Path.Combine(klasorYolu, dosyaAdi);

        await using var stream = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(stream);

        return (true, $"/uploads/pets/{dosyaAdi}", null);
    }
}
