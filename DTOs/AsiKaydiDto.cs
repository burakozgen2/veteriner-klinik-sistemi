using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

public class AsiKaydiDto
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }

    public string? EvcilHayvanAdi { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150)]
    public string AsiAdi { get; set; } = string.Empty;

    [Required]
    public DateTime YapildigiTarih { get; set; }

    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    public string? Notlar { get; set; }
}
