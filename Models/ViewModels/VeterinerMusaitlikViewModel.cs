using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Models.ViewModels;

public class VeterinerMusaitlikViewModel
{
    [Required]
    public int VeterinerId { get; set; }

    public string VeterinerAdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; } = new TimeSpan(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; } = new TimeSpan(17, 0, 0);

    public List<VeterinerMusaitlikDto> MevcutMusaitlikler { get; set; } = new();

    public static string TurkceGunAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

    public static IReadOnlyList<(DayOfWeek Gun, string Ad)> GunlerSirali { get; } = new List<(DayOfWeek, string)>
    {
        (DayOfWeek.Monday, "Pazartesi"),
        (DayOfWeek.Tuesday, "Salı"),
        (DayOfWeek.Wednesday, "Çarşamba"),
        (DayOfWeek.Thursday, "Perşembe"),
        (DayOfWeek.Friday, "Cuma"),
        (DayOfWeek.Saturday, "Cumartesi"),
        (DayOfWeek.Sunday, "Pazar")
    };
}
