using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

public class RandevuOlusturDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Randevu başlangıç zamanı zorunludur.")]
    public DateTime BaslangicZamani { get; set; }
}
