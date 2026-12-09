using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

public class VeterinerDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kullanıcı seçimi zorunludur.")]
    public string ApplicationUserId { get; set; } = string.Empty;

    [Required]
    public int KlinikId { get; set; }

    public string? KlinikAdi { get; set; }

    [Required(ErrorMessage = "Ad soyad bilgisi zorunludur.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    public List<int> HizmetIdleri { get; set; } = new();
    public List<string> HizmetAdlari { get; set; } = new();
}
