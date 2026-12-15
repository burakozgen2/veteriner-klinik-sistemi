using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Mcp;

[McpServerToolType]
public class VeterinerMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly IKlinikService _klinikService;
    private readonly IVeterinerService _veterinerService;
    private readonly IHayvanVeAsiService _hayvanVeAsiService;
    private readonly IRandevuService _randevuService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerMcpTools(
        IKlinikService klinikService,
        IVeterinerService veterinerService,
        IHayvanVeAsiService hayvanVeAsiService,
        IRandevuService randevuService,
        IHttpContextAccessor httpContextAccessor,
        UserManager<ApplicationUser> userManager)
    {
        _klinikService = klinikService;
        _veterinerService = veterinerService;
        _hayvanVeAsiService = hayvanVeAsiService;
        _randevuService = randevuService;
        _httpContextAccessor = httpContextAccessor;
        _userManager = userManager;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte sunulan aktif hizmetleri (Id, Ad, Süre, Ücret, Açıklama) listeler.")]
    public async Task<string> HizmetleriListele()
    {
        var result = await _klinikService.HizmetleriGetirAsync();
        if (!result.Basarili)
        {
            return $"Hizmetler getirilemedi: {result.Mesaj}";
        }

        var liste = (result.Veri ?? new List<HizmetDto>()).Select(h => new
        {
            h.Id,
            h.Ad,
            SureDakika = h.SureDakika,
            UcretTL = h.Ucret,
            h.Aciklama
        });

        return JsonSerializer.Serialize(liste, JsonOptions);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmetId ve tarih (yyyy-MM-dd) için o gün boş olan veteriner hekimleri ve uygun saat aralıklarını getirir.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin sayısal ID değeri (ör. 1).")] int hizmetId,
        [Description("Sorgulanacak tarih (yyyy-MM-dd formatında, ör. 2026-12-20).")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
        {
            return "Geçersiz tarih formatı. Lütfen 'yyyy-MM-dd' formatında bir tarih giriniz (ör. 2026-12-20).";
        }

        var result = await _veterinerService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
        if (!result.Basarili)
        {
            return $"Uygun saatler getirilemedi: {result.Mesaj}";
        }

        var slotlar = result.Veri ?? new List<UygunSaatDto>();
        if (slotlar.Count == 0)
        {
            return $"{secilenTarih:yyyy-MM-dd} tarihinde bu hizmet için uygun saat bulunamadı.";
        }

        var ozet = slotlar.Select(s => new
        {
            s.VeterinerId,
            s.VeterinerAdSoyad,
            s.UzmanlikAlani,
            s.HizmetAdi,
            Tarih = s.Tarih.ToString("yyyy-MM-dd"),
            Baslangic = s.BaslangicSaati.ToString(@"hh\:mm"),
            Bitis = s.BitisSaati.ToString(@"hh\:mm")
        });

        return JsonSerializer.Serialize(ozet, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanları arasında hayvanAdi ile eşleşen hayvanın geçmiş ve yaklaşan aşı takvimini getirir.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi)
    {
        var (userId, roller, hata) = await KullaniciBaglamiGetirAsync();
        if (userId == null)
        {
            return hata!;
        }

        var hayvanResult = await HayvanBulAsync(userId, roller, hayvanAdi);
        if (!hayvanResult.Basarili || hayvanResult.Veri == null)
        {
            return hayvanResult.Mesaj;
        }

        var takvimResult = await _hayvanVeAsiService.AsiTakvimiGetirAsync(userId, roller, hayvanResult.Veri.Id);
        if (!takvimResult.Basarili || takvimResult.Veri == null || takvimResult.Veri.Count == 0)
        {
            return $"Aşı takvimi getirilemedi: {takvimResult.Mesaj}";
        }

        return JsonSerializer.Serialize(takvimResult.Veri.First(), JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanı adına belirtilen tarih ve saate (yyyy-MM-dd HH:mm) 'Bekliyor' durumunda yeni randevu oluşturur.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi,
        [Description("Seçilen hizmetin ID değeri.")] int hizmetId,
        [Description("Seçilen veterinerin ID değeri.")] int veterinerId,
        [Description("Randevu başlangıç tarih ve saati (yyyy-MM-dd HH:mm formatında, ör. 2026-12-21 10:00).")] string tarihSaat)
    {
        var (userId, roller, hata) = await KullaniciBaglamiGetirAsync();
        if (userId == null)
        {
            return hata!;
        }

        if (!DateTime.TryParseExact(tarihSaat.Trim(), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicZamani))
        {
            return "Geçersiz tarih/saat formatı. Lütfen 'yyyy-MM-dd HH:mm' formatında giriniz (ör. 2026-12-21 10:00).";
        }

        var hayvanResult = await HayvanBulAsync(userId, roller, hayvanAdi);
        if (!hayvanResult.Basarili || hayvanResult.Veri == null)
        {
            return hayvanResult.Mesaj;
        }

        var dto = new RandevuOlusturDto
        {
            EvcilHayvanId = hayvanResult.Veri.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicZamani = baslangicZamani
        };

        var result = await _randevuService.RandevuOlusturAsync(dto, userId, roller);
        if (!result.Basarili || result.Veri == null)
        {
            return $"Randevu oluşturulamadı ({result.HataKodu}): {result.Mesaj}";
        }

        return JsonSerializer.Serialize(new
        {
            Mesaj = result.Mesaj,
            Randevu = new
            {
                result.Veri.Id,
                result.Veri.EvcilHayvanAdi,
                result.Veri.VeterinerAdSoyad,
                result.Veri.HizmetAdi,
                Baslangic = result.Veri.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
                Bitis = result.Veri.BitisZamani.ToString("yyyy-MM-dd HH:mm"),
                result.Veri.Ucret,
                Durum = result.Veri.Durum.ToString()
            }
        }, JsonOptions);
    }

    private async Task<(string? UserId, IList<string> Roller, string? Hata)> KullaniciBaglamiGetirAsync()
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return (null, Array.Empty<string>(), "Yetkisiz erişim: Lütfen geçerli bir MCP API anahtarı (X-Api-Key veya Bearer token) gönderiniz.");
        }

        var user = await _userManager.GetUserAsync(principal);
        if (user == null)
        {
            return (null, Array.Empty<string>(), "Kullanıcı hesabı bulunamadı.");
        }

        var roller = await _userManager.GetRolesAsync(user);
        return (user.Id, roller, null);
    }

    private async Task<ServiceResult<EvcilHayvanDto>> HayvanBulAsync(string userId, IList<string> roller, string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return ServiceResult<EvcilHayvanDto>.Fail("Evcil hayvan adı boş olamaz.");
        }

        // Üye yalnızca kendi hayvanlarını görür (IDOR koruması servis katmanında sağlanır)
        var listeResult = await _hayvanVeAsiService.HayvanlariGetirAsync(userId, roller);
        if (!listeResult.Basarili)
        {
            return ServiceResult<EvcilHayvanDto>.Fail(listeResult.Mesaj, listeResult.HataKodu);
        }

        var aranan = hayvanAdi.Trim();
        var hayvanlar = listeResult.Veri ?? new List<EvcilHayvanDto>();

        var eslesen = hayvanlar.FirstOrDefault(h => string.Equals(h.Ad, aranan, StringComparison.OrdinalIgnoreCase))
            ?? hayvanlar.FirstOrDefault(h => h.Ad.Contains(aranan, StringComparison.OrdinalIgnoreCase));

        if (eslesen == null)
        {
            return ServiceResult<EvcilHayvanDto>.Fail(
                $"Size ait '{aranan}' adında bir evcil hayvan bulunamadı.",
                "HAYVAN_BULUNAMADI");
        }

        return ServiceResult<EvcilHayvanDto>.Success(eslesen);
    }
}
