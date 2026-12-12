using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad en fazla 100 karakter olabilir.")]
    [Display(Name = "Evcil Hayvan Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçimi zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Irk en fazla 100 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.01, 2000, ErrorMessage = "Kilo 0.01 ile 2000 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; } = 1.0;

    [Display(Name = "Mevcut Fotoğraf")]
    public string? MevcutFotografUrl { get; set; }

    [Display(Name = "Fotoğraf Yükle (Opsiyonel, maks. 5 MB)")]
    public IFormFile? FotografDosyasi { get; set; }
}
