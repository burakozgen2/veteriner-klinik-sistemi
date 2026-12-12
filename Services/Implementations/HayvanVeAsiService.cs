using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Services.Implementations;

public class HayvanVeAsiService : IHayvanVeAsiService
{
    private readonly ApplicationDbContext _context;

    public HayvanVeAsiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<EvcilHayvanDto>>> HayvanlariGetirAsync(string userId, IEnumerable<string> roller, string? hedefSahipId = null)
    {
        bool yetkiliPersonel = AdminVeyaVeterinerMi(roller);

        if (!yetkiliPersonel && !string.IsNullOrWhiteSpace(hedefSahipId) && hedefSahipId != userId)
        {
            return ServiceResult<List<EvcilHayvanDto>>.Fail(
                "Başka bir kullanıcının evcil hayvan kayıtlarına erişim yetkiniz yok.",
                "YETKISIZ_ERISIM");
        }

        var query = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .AsQueryable();

        if (!yetkiliPersonel)
        {
            query = query.Where(e => e.SahipId == userId);
        }
        else if (!string.IsNullOrWhiteSpace(hedefSahipId))
        {
            query = query.Where(e => e.SahipId == hedefSahipId);
        }

        var hayvanlar = await query
            .OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanDto
            {
                Id = e.Id,
                SahipId = e.SahipId,
                SahipAdSoyad = (e.Sahip.Ad + " " + e.Sahip.Soyad).Trim(),
                Ad = e.Ad,
                Tur = e.Tur,
                Irk = e.Irk,
                DogumTarihi = e.DogumTarihi,
                Kilo = e.Kilo,
                FotografUrl = e.FotografUrl
            })
            .ToListAsync();

        return ServiceResult<List<EvcilHayvanDto>>.Success(hayvanlar);
    }

    public async Task<ServiceResult<EvcilHayvanDto>> HayvanGetirByIdAsync(int hayvanId, string userId, IEnumerable<string> roller)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .FirstOrDefaultAsync(e => e.Id == hayvanId);

        if (hayvan == null)
        {
            return ServiceResult<EvcilHayvanDto>.Fail("Evcil hayvan kaydı bulunamadı.", "HAYVAN_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(hayvan.SahipId, userId, roller))
        {
            return ServiceResult<EvcilHayvanDto>.Fail(
                "Bu evcil hayvan kaydını görüntüleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        return ServiceResult<EvcilHayvanDto>.Success(MapToHayvanDto(hayvan));
    }

    public async Task<ServiceResult<EvcilHayvanDto>> HayvanEkleAsync(EvcilHayvanDto dto, string userId, IEnumerable<string> roller)
    {
        bool yetkiliPersonel = AdminVeyaVeterinerMi(roller);
        string sahipId = yetkiliPersonel && !string.IsNullOrWhiteSpace(dto.SahipId)
            ? dto.SahipId
            : userId;

        if (!yetkiliPersonel && !string.IsNullOrWhiteSpace(dto.SahipId) && dto.SahipId != userId)
        {
            return ServiceResult<EvcilHayvanDto>.Fail(
                "Başka bir kullanıcı adına evcil hayvan kaydı oluşturamazsınız.",
                "YETKISIZ_ERISIM");
        }

        var sahip = await _context.Users.FindAsync(sahipId);
        if (sahip == null)
        {
            return ServiceResult<EvcilHayvanDto>.Fail("Hayvan sahibi kullanıcı bulunamadı.", "KULLANICI_BULUNAMADI");
        }

        var hayvan = new EvcilHayvan
        {
            SahipId = sahipId,
            Ad = dto.Ad.Trim(),
            Tur = dto.Tur.Trim(),
            Irk = dto.Irk?.Trim(),
            DogumTarihi = dto.DogumTarihi,
            Kilo = dto.Kilo,
            FotografUrl = dto.FotografUrl?.Trim()
        };

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        hayvan.Sahip = sahip;
        return ServiceResult<EvcilHayvanDto>.Success(MapToHayvanDto(hayvan), "Evcil hayvan kaydı oluşturuldu.");
    }

    public async Task<ServiceResult<EvcilHayvanDto>> HayvanGuncelleAsync(EvcilHayvanDto dto, string userId, IEnumerable<string> roller)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.Sahip)
            .FirstOrDefaultAsync(e => e.Id == dto.Id);

        if (hayvan == null)
        {
            return ServiceResult<EvcilHayvanDto>.Fail("Güncellenecek evcil hayvan kaydı bulunamadı.", "HAYVAN_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(hayvan.SahipId, userId, roller))
        {
            return ServiceResult<EvcilHayvanDto>.Fail(
                "Bu evcil hayvan kaydını güncelleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        hayvan.Ad = dto.Ad.Trim();
        hayvan.Tur = dto.Tur.Trim();
        hayvan.Irk = dto.Irk?.Trim();
        hayvan.DogumTarihi = dto.DogumTarihi;
        hayvan.Kilo = dto.Kilo;
        hayvan.FotografUrl = dto.FotografUrl?.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<EvcilHayvanDto>.Success(MapToHayvanDto(hayvan), "Evcil hayvan kaydı güncellendi.");
    }

    public async Task<ServiceResult<bool>> HayvanSilAsync(int hayvanId, string userId, IEnumerable<string> roller)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(hayvanId);
        if (hayvan == null)
        {
            return ServiceResult<bool>.Fail("Silinecek evcil hayvan kaydı bulunamadı.", "HAYVAN_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(hayvan.SahipId, userId, roller))
        {
            return ServiceResult<bool>.Fail(
                "Bu evcil hayvan kaydını silme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        bool randevuVarMi = await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId);
        if (randevuVarMi)
        {
            return ServiceResult<bool>.Fail(
                "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.",
                "HAYVAN_ILISKILI_KAYIT");
        }

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true, "Evcil hayvan kaydı silindi.");
    }

    public async Task<ServiceResult<AsiKaydiDto>> AsiKaydiGetirByIdAsync(int asiKaydiId, string userId, IEnumerable<string> roller)
    {
        var asi = await _context.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiKaydiId);

        if (asi == null)
        {
            return ServiceResult<AsiKaydiDto>.Fail("Aşı kaydı bulunamadı.", "ASI_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(asi.EvcilHayvan.SahipId, userId, roller))
        {
            return ServiceResult<AsiKaydiDto>.Fail(
                "Bu aşı kaydını görüntüleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        return ServiceResult<AsiKaydiDto>.Success(MapToAsiDto(asi, asi.EvcilHayvan.Ad));
    }

    public async Task<ServiceResult<List<AsiKaydiDto>>> AsiKayitlariniGetirAsync(int evcilHayvanId, string userId, IEnumerable<string> roller)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan == null)
        {
            return ServiceResult<List<AsiKaydiDto>>.Fail("Evcil hayvan kaydı bulunamadı.", "HAYVAN_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(hayvan.SahipId, userId, roller))
        {
            return ServiceResult<List<AsiKaydiDto>>.Fail(
                "Bu evcil hayvanın aşı kayıtlarını görüntüleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        var asilar = await _context.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == evcilHayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAdi = hayvan.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToListAsync();

        return ServiceResult<List<AsiKaydiDto>>.Success(asilar);
    }

    public async Task<ServiceResult<AsiKaydiDto>> AsiKaydiEkleAsync(AsiKaydiDto dto, string userId, IEnumerable<string> roller)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(dto.EvcilHayvanId);
        if (hayvan == null)
        {
            return ServiceResult<AsiKaydiDto>.Fail("Evcil hayvan kaydı bulunamadı.", "HAYVAN_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(hayvan.SahipId, userId, roller))
        {
            return ServiceResult<AsiKaydiDto>.Fail(
                "Bu evcil hayvana aşı kaydı ekleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        if (dto.SonrakiDozTarihi.HasValue && dto.SonrakiDozTarihi.Value.Date < dto.YapildigiTarih.Date)
        {
            return ServiceResult<AsiKaydiDto>.Fail(
                "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.",
                "GECERSIZ_TARIH");
        }

        var asi = new AsiKaydi
        {
            EvcilHayvanId = dto.EvcilHayvanId,
            AsiAdi = dto.AsiAdi.Trim(),
            YapildigiTarih = dto.YapildigiTarih,
            SonrakiDozTarihi = dto.SonrakiDozTarihi,
            Notlar = dto.Notlar?.Trim()
        };

        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();

        return ServiceResult<AsiKaydiDto>.Success(MapToAsiDto(asi, hayvan.Ad), "Aşı kaydı eklendi.");
    }

    public async Task<ServiceResult<AsiKaydiDto>> AsiKaydiGuncelleAsync(AsiKaydiDto dto, string userId, IEnumerable<string> roller)
    {
        var asi = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == dto.Id);

        if (asi == null)
        {
            return ServiceResult<AsiKaydiDto>.Fail("Güncellenecek aşı kaydı bulunamadı.", "ASI_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(asi.EvcilHayvan.SahipId, userId, roller))
        {
            return ServiceResult<AsiKaydiDto>.Fail(
                "Bu aşı kaydını güncelleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        if (dto.SonrakiDozTarihi.HasValue && dto.SonrakiDozTarihi.Value.Date < dto.YapildigiTarih.Date)
        {
            return ServiceResult<AsiKaydiDto>.Fail(
                "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.",
                "GECERSIZ_TARIH");
        }

        asi.AsiAdi = dto.AsiAdi.Trim();
        asi.YapildigiTarih = dto.YapildigiTarih;
        asi.SonrakiDozTarihi = dto.SonrakiDozTarihi;
        asi.Notlar = dto.Notlar?.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<AsiKaydiDto>.Success(MapToAsiDto(asi, asi.EvcilHayvan.Ad), "Aşı kaydı güncellendi.");
    }

    public async Task<ServiceResult<bool>> AsiKaydiSilAsync(int asiKaydiId, string userId, IEnumerable<string> roller)
    {
        var asi = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiKaydiId);

        if (asi == null)
        {
            return ServiceResult<bool>.Fail("Silinecek aşı kaydı bulunamadı.", "ASI_BULUNAMADI");
        }

        if (!ErisimYetkisiVarMi(asi.EvcilHayvan.SahipId, userId, roller))
        {
            return ServiceResult<bool>.Fail(
                "Bu aşı kaydını silme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true, "Aşı kaydı silindi.");
    }

    public async Task<ServiceResult<List<AsiTakvimiRaporDto>>> AsiTakvimiGetirAsync(string userId, IEnumerable<string> roller, int? evcilHayvanId = null)
    {
        bool yetkiliPersonel = AdminVeyaVeterinerMi(roller);

        var query = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .AsQueryable();

        if (evcilHayvanId.HasValue)
        {
            query = query.Where(e => e.Id == evcilHayvanId.Value);
        }
        else if (!yetkiliPersonel)
        {
            query = query.Where(e => e.SahipId == userId);
        }

        var hayvanlar = await query.OrderBy(e => e.Ad).ToListAsync();

        if (evcilHayvanId.HasValue)
        {
            var tekHayvan = hayvanlar.FirstOrDefault();
            if (tekHayvan == null)
            {
                return ServiceResult<List<AsiTakvimiRaporDto>>.Fail("Evcil hayvan kaydı bulunamadı.", "HAYVAN_BULUNAMADI");
            }

            if (!ErisimYetkisiVarMi(tekHayvan.SahipId, userId, roller))
            {
                return ServiceResult<List<AsiTakvimiRaporDto>>.Fail(
                    "Bu evcil hayvanın aşı takvimini görüntüleme yetkiniz bulunmamaktadır.",
                    "YETKISIZ_ERISIM");
            }
        }

        var bugun = DateTime.Today;
        var raporlar = hayvanlar.Select(hayvan =>
        {
            var gecmisAsilar = hayvan.AsiKayitlari
                .Where(a => a.YapildigiTarih.Date <= bugun)
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => MapToAsiDto(a, hayvan.Ad))
                .ToList();

            var yaklasanAsilar = hayvan.AsiKayitlari
                .Where(a =>
                    a.YapildigiTarih.Date > bugun ||
                    (a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun))
                .OrderBy(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .Select(a => MapToAsiDto(a, hayvan.Ad))
                .ToList();

            return new AsiTakvimiRaporDto
            {
                EvcilHayvanId = hayvan.Id,
                EvcilHayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                GecmisAsilar = gecmisAsilar,
                YaklasanAsilar = yaklasanAsilar
            };
        }).ToList();

        return ServiceResult<List<AsiTakvimiRaporDto>>.Success(raporlar);
    }

    private static bool AdminVeyaVeterinerMi(IEnumerable<string> roller) =>
        roller.Any(r =>
            string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r, "Veteriner", StringComparison.OrdinalIgnoreCase));

    private static bool ErisimYetkisiVarMi(string sahipId, string userId, IEnumerable<string> roller) =>
        AdminVeyaVeterinerMi(roller) || string.Equals(sahipId, userId, StringComparison.Ordinal);

    private static EvcilHayvanDto MapToHayvanDto(EvcilHayvan e) => new()
    {
        Id = e.Id,
        SahipId = e.SahipId,
        SahipAdSoyad = e.Sahip != null ? e.Sahip.AdSoyad : null,
        Ad = e.Ad,
        Tur = e.Tur,
        Irk = e.Irk,
        DogumTarihi = e.DogumTarihi,
        Kilo = e.Kilo,
        FotografUrl = e.FotografUrl
    };

    private static AsiKaydiDto MapToAsiDto(AsiKaydi a, string hayvanAdi) => new()
    {
        Id = a.Id,
        EvcilHayvanId = a.EvcilHayvanId,
        EvcilHayvanAdi = hayvanAdi,
        AsiAdi = a.AsiAdi,
        YapildigiTarih = a.YapildigiTarih,
        SonrakiDozTarihi = a.SonrakiDozTarihi,
        Notlar = a.Notlar
    };
}
