namespace VeterinerKlinikSistemi.DTOs;

public class ServiceResult<T>
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public T? Veri { get; set; }
    public string? HataKodu { get; set; }

    public static ServiceResult<T> Success(T veri, string mesaj = "İşlem başarıyla tamamlandı.")
    {
        return new ServiceResult<T>
        {
            Basarili = true,
            Mesaj = mesaj,
            Veri = veri,
            HataKodu = null
        };
    }

    public static ServiceResult<T> Fail(string mesaj, string? hataKodu = null)
    {
        return new ServiceResult<T>
        {
            Basarili = false,
            Mesaj = mesaj,
            Veri = default,
            HataKodu = hataKodu
        };
    }
}
