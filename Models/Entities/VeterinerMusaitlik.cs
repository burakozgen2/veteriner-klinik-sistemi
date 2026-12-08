using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Entities;

public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Required]
    public int VeterinerId { get; set; }

    [Required]
    public DayOfWeek Gun { get; set; }

    [Required]
    public TimeSpan BaslangicSaati { get; set; }

    [Required]
    public TimeSpan BitisSaati { get; set; }

    // Navigation Property
    public Veteriner Veteriner { get; set; } = null!;
}
