using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class HizmetViewModel
{
    public int Id { get; set; }

    [Required]
    public int KlinikId { get; set; }

    public string? KlinikAdi { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre alanı zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; } = 30;

    [Required(ErrorMessage = "Ücret alanı zorunludur.")]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 ile 1.000.000 arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }
}
