using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class AdminKlinikIndexViewModel
{
    public KlinikViewModel Klinik { get; set; } = new();
    public List<HizmetDto> Hizmetler { get; set; } = new();
}
