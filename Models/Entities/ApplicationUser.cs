using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [StringLength(250)]
    public string? Adres { get; set; }

    [StringLength(100)]
    public string? McpApiKey { get; set; }

    public DateTime KayitTarihi { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string AdSoyad => $"{Ad} {Soyad}".Trim();

    // Navigation Properties
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    public Veteriner? VeterinerProfili { get; set; }
}
