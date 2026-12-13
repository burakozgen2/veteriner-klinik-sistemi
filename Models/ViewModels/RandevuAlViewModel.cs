using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class RandevuAlViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime SecilenTarih { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Uygun bir randevu saati seçiniz.")]
    [Display(Name = "Saat")]
    public TimeSpan SecilenSaat { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar (Opsiyonel)")]
    public string? Notlar { get; set; }

    public List<EvcilHayvanDto> Hayvanlar { get; set; } = new();
    public List<HizmetDto> Hizmetler { get; set; } = new();
    public List<VeterinerDto> Veterinerler { get; set; } = new();
}
