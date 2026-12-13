using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class MuayeneNotuViewModel
{
    public int RandevuId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string SahipAdSoyad { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public DateTime RandevuTarihi { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = string.Empty;
}
