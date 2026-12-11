using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class VeterinerEkleViewModel
{
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SecilenHizmetIdleri { get; set; } = new();

    public List<HizmetDto> MevcutHizmetler { get; set; } = new();
}
