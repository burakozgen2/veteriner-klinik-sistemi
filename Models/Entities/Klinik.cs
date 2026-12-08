using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Entities;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300)]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon alanı zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    [Required]
    public TimeSpan AcilisSaati { get; set; }

    [Required]
    public TimeSpan KapanisSaati { get; set; }

    // Navigation Properties
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
