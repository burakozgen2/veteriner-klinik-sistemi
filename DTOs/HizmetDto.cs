using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

public class HizmetDto
{
    public int Id { get; set; }

    [Required]
    public int KlinikId { get; set; }

    public string? KlinikAdi { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Range(0, 1000000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    public decimal Ucret { get; set; }
}
