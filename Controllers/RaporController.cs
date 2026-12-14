using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class RaporController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
