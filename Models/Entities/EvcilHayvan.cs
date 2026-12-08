using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Irk { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime DogumTarihi { get; set; }

    [Range(0.01, 2000, ErrorMessage = "Kilo geçerli bir pozitif değer olmalıdır.")]
    public double Kilo { get; set; }

    [StringLength(500)]
    public string? FotografUrl { get; set; }

    // Navigation Properties
    public ApplicationUser Sahip { get; set; } = null!;
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
