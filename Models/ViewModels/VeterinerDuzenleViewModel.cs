using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class VeterinerDuzenleViewModel
{
    public int Id { get; set; }
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SecilenHizmetIdleri { get; set; } = new();

    public List<HizmetDto> MevcutHizmetler { get; set; } = new();
}
