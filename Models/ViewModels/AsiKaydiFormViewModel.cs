using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class AsiKaydiFormViewModel
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Aşı adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapildigiTarih { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi (Opsiyonel)")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }
}
