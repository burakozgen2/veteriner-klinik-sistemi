using VeterinerKlinikSistemi.Models.Enums;

namespace VeterinerKlinikSistemi.DTOs;

public class RandevuDetayDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string EvcilHayvanTur { get; set; } = string.Empty;
    public string SahipId { get; set; } = string.Empty;
    public string SahipAdSoyad { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; }
    public string? MuayeneNotu { get; set; }
}
