namespace VeterinerKlinikSistemi.DTOs;

public class AsiTakvimiRaporDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
    public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
}
