using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

public class VeterinerMusaitlikDto
{
    public int Id { get; set; }

    [Required]
    public int VeterinerId { get; set; }

    public string? VeterinerAdSoyad { get; set; }

    [Required]
    public DayOfWeek Gun { get; set; }

    [Required]
    public TimeSpan BaslangicSaati { get; set; }

    [Required]
    public TimeSpan BitisSaati { get; set; }
}
