using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class KlinikViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon alanı zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; }
}
