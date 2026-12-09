using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Services.Implementations;

public class KlinikService : IKlinikService
{
    private readonly ApplicationDbContext _context;

    public KlinikService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<KlinikDto>> KlinikGetirAsync(int? klinikId = null)
    {
        var query = _context.Klinikler.AsNoTracking();
        var klinik = klinikId.HasValue
            ? await query.FirstOrDefaultAsync(k => k.Id == klinikId.Value)
            : await query.OrderBy(k => k.Id).FirstOrDefaultAsync();

        if (klinik == null)
        {
            return ServiceResult<KlinikDto>.Fail("Klinik bilgisi bulunamadı.", "KLINIK_BULUNAMADI");
        }

        return ServiceResult<KlinikDto>.Success(MapToKlinikDto(klinik));
    }

    public async Task<ServiceResult<List<KlinikDto>>> TumKlinikleriGetirAsync()
    {
        var klinikler = await _context.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .Select(k => new KlinikDto
            {
                Id = k.Id,
                Ad = k.Ad,
                Adres = k.Adres,
                Telefon = k.Telefon,
                AcilisSaati = k.AcilisSaati,
                KapanisSaati = k.KapanisSaati
            })
            .ToListAsync();

        return ServiceResult<List<KlinikDto>>.Success(klinikler);
    }

    public async Task<ServiceResult<KlinikDto>> KlinikGuncelleAsync(KlinikDto dto)
    {
        if (dto.AcilisSaati >= dto.KapanisSaati)
        {
            return ServiceResult<KlinikDto>.Fail(
                "Açılış saati kapanış saatinden önce olmalıdır.",
                "GECERSIZ_CALISMA_SAATI");
        }

        var klinik = await _context.Klinikler.FindAsync(dto.Id);
        if (klinik == null)
        {
            return ServiceResult<KlinikDto>.Fail("Güncellenecek klinik bulunamadı.", "KLINIK_BULUNAMADI");
        }

        klinik.Ad = dto.Ad.Trim();
        klinik.Adres = dto.Adres.Trim();
        klinik.Telefon = dto.Telefon.Trim();
        klinik.AcilisSaati = dto.AcilisSaati;
        klinik.KapanisSaati = dto.KapanisSaati;

        await _context.SaveChangesAsync();
        return ServiceResult<KlinikDto>.Success(MapToKlinikDto(klinik), "Klinik bilgileri güncellendi.");
    }

    public async Task<ServiceResult<List<HizmetDto>>> HizmetleriGetirAsync(int? klinikId = null)
    {
        var query = _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .AsQueryable();

        if (klinikId.HasValue)
        {
            query = query.Where(h => h.KlinikId == klinikId.Value);
        }

        var hizmetler = await query
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                KlinikAdi = h.Klinik.Ad,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .ToListAsync();

        return ServiceResult<List<HizmetDto>>.Success(hizmetler);
    }

    public async Task<ServiceResult<HizmetDto>> HizmetGetirByIdAsync(int id)
    {
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
        {
            return ServiceResult<HizmetDto>.Fail("Hizmet bulunamadı.", "HIZMET_BULUNAMADI");
        }

        return ServiceResult<HizmetDto>.Success(MapToHizmetDto(hizmet, hizmet.Klinik.Ad));
    }

    public async Task<ServiceResult<HizmetDto>> HizmetEkleAsync(HizmetDto dto)
    {
        var klinik = await _context.Klinikler.FindAsync(dto.KlinikId);
        if (klinik == null)
        {
            return ServiceResult<HizmetDto>.Fail("Belirtilen klinik bulunamadı.", "KLINIK_BULUNAMADI");
        }

        var hizmet = new Hizmet
        {
            KlinikId = dto.KlinikId,
            Ad = dto.Ad.Trim(),
            Aciklama = dto.Aciklama?.Trim(),
            SureDakika = dto.SureDakika,
            Ucret = dto.Ucret
        };

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        return ServiceResult<HizmetDto>.Success(MapToHizmetDto(hizmet, klinik.Ad), "Hizmet başarıyla eklendi.");
    }

    public async Task<ServiceResult<HizmetDto>> HizmetGuncelleAsync(HizmetDto dto)
    {
        var hizmet = await _context.Hizmetler.FindAsync(dto.Id);
        if (hizmet == null)
        {
            return ServiceResult<HizmetDto>.Fail("Güncellenecek hizmet bulunamadı.", "HIZMET_BULUNAMADI");
        }

        var klinik = await _context.Klinikler.FindAsync(dto.KlinikId);
        if (klinik == null)
        {
            return ServiceResult<HizmetDto>.Fail("Belirtilen klinik bulunamadı.", "KLINIK_BULUNAMADI");
        }

        hizmet.KlinikId = dto.KlinikId;
        hizmet.Ad = dto.Ad.Trim();
        hizmet.Aciklama = dto.Aciklama?.Trim();
        hizmet.SureDakika = dto.SureDakika;
        hizmet.Ucret = dto.Ucret;

        await _context.SaveChangesAsync();
        return ServiceResult<HizmetDto>.Success(MapToHizmetDto(hizmet, klinik.Ad), "Hizmet başarıyla güncellendi.");
    }

    public async Task<ServiceResult<bool>> HizmetSilAsync(int id)
    {
        var hizmet = await _context.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
        {
            return ServiceResult<bool>.Fail("Silinecek hizmet bulunamadı.", "HIZMET_BULUNAMADI");
        }

        bool randevudaKullaniliyor = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
        if (randevudaKullaniliyor)
        {
            return ServiceResult<bool>.Fail(
                "Bu hizmete ait randevu kayıtları bulunduğu için silinemez.",
                "HIZMET_ILISKILI_KAYIT");
        }

        hizmet.Veterinerler.Clear();
        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true, "Hizmet başarıyla silindi.");
    }

    private static KlinikDto MapToKlinikDto(Klinik k) => new()
    {
        Id = k.Id,
        Ad = k.Ad,
        Adres = k.Adres,
        Telefon = k.Telefon,
        AcilisSaati = k.AcilisSaati,
        KapanisSaati = k.KapanisSaati
    };

    private static HizmetDto MapToHizmetDto(Hizmet h, string klinikAdi) => new()
    {
        Id = h.Id,
        KlinikId = h.KlinikId,
        KlinikAdi = klinikAdi,
        Ad = h.Ad,
        Aciklama = h.Aciklama,
        SureDakika = h.SureDakika,
        Ucret = h.Ucret
    };
}
