using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Controllers;

public class HomeController : Controller
{
    private readonly IKlinikService _klinikService;

    public HomeController(IKlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index()
    {
        var klinikResult = await _klinikService.KlinikGetirAsync();
        var hizmetResult = await _klinikService.HizmetleriGetirAsync(klinikResult.Veri?.Id);

        var vm = new HomeIndexViewModel
        {
            Klinik = klinikResult.Veri,
            Hizmetler = hizmetResult.Veri ?? new()
        };

        return View(vm);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
