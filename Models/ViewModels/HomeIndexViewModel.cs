using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class HomeIndexViewModel
{
    public KlinikDto? Klinik { get; set; }
    public List<HizmetDto> Hizmetler { get; set; } = new();
}
