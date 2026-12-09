using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

public class EvcilHayvanDto
{
    public int Id { get; set; }

    public string SahipId { get; set; } = string.Empty;
    public string? SahipAdSoyad { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Irk { get; set; }

    [Required]
    public DateTime DogumTarihi { get; set; }

    [Range(0.01, 2000, ErrorMessage = "Kilo pozitif bir değer olmalıdır.")]
    public double Kilo { get; set; }

    [StringLength(500)]
    public string? FotografUrl { get; set; }
}
