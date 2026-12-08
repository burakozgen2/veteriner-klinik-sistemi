using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    [Required]
    public string ApplicationUserId { get; set; } = string.Empty;

    [Required]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Veteriner ad soyad bilgisi zorunludur.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    // Navigation Properties
    public ApplicationUser ApplicationUser { get; set; } = null!;
    public Klinik Klinik { get; set; } = null!;
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
