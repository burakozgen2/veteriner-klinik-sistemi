using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.Models.Enums;

namespace VeterinerKlinikSistemi.Models.Entities;

public class Randevu
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }

    [Required]
    public int VeterinerId { get; set; }

    [Required]
    public int HizmetId { get; set; }

    [Required]
    public DateTime BaslangicZamani { get; set; }

    [Required]
    public DateTime BitisZamani { get; set; }

    [Range(0, 1000000)]
    public decimal Ucret { get; set; }

    [Required]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(1000)]
    public string? MuayeneNotu { get; set; }

    // Navigation Properties
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
}
