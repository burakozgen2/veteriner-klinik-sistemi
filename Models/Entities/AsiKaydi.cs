using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150)]
    public string AsiAdi { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    public string? Notlar { get; set; }

    // Navigation Property
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
}
