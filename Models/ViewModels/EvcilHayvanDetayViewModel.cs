using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class EvcilHayvanDetayViewModel
{
    public EvcilHayvanDto Hayvan { get; set; } = new();
    public AsiTakvimiRaporDto AsiTakvimi { get; set; } = new();
}
