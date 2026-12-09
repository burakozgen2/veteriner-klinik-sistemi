namespace VeterinerKlinikSistemi.DTOs;

public class HizmetCiroRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}
