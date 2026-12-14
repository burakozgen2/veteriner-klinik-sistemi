using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.Enums;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Services.Implementations;

public class RandevuService : IRandevuService
{
    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<RandevuDetayDto>> RandevuOlusturAsync(RandevuOlusturDto dto, string userId, IEnumerable<string> roller)
    {
        if (dto.BaslangicZamani <= DateTime.Now)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Geçmiş bir tarih veya saat için randevu oluşturulamaz.",
                "GECERSIZ_TARIH");
        }

        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.Sahip)
            .FirstOrDefaultAsync(e => e.Id == dto.EvcilHayvanId);

        if (hayvan == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Evcil hayvan bulunamadı.", "HAYVAN_BULUNAMADI");
        }

        if (!AdminVeyaVeterinerMi(roller) && hayvan.SahipId != userId)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Başka bir kullanıcıya ait evcil hayvan için randevu oluşturamazsınız.",
                "YETKISIZ_ERISIM");
        }

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == dto.HizmetId);

        if (hizmet == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Seçilen hizmet bulunamadı.", "HIZMET_BULUNAMADI");
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);

        if (veteriner == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Seçilen veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        // 1. Veteriner seçilen hizmeti verebiliyor mu?
        if (!veteriner.Hizmetler.Any(h => h.Id == dto.HizmetId))
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                $"{veteriner.AdSoyad}, '{hizmet.Ad}' hizmetini vermemektedir.",
                "VETERINER_HIZMET_UYUMSUZ");
        }

        // 2. Bitiş zamanını hizmet süresine göre hesapla ve klinik/müsaitlik saatlerini kontrol et
        var bitisZamani = dto.BaslangicZamani.AddMinutes(hizmet.SureDakika);
        if (bitisZamani.Date != dto.BaslangicZamani.Date)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Randevu süresi gün sonunu aşamaz.",
                "GECERSIZ_SAAT_ARALIGI");
        }

        var baslangicSaati = dto.BaslangicZamani.TimeOfDay;
        var bitisSaati = bitisZamani.TimeOfDay;

        if (baslangicSaati < hizmet.Klinik.AcilisSaati || bitisSaati > hizmet.Klinik.KapanisSaati)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                $"Seçilen saat aralığı klinik çalışma saatleri ({hizmet.Klinik.AcilisSaati:hh\\:mm} - {hizmet.Klinik.KapanisSaati:hh\\:mm}) dışındadır.",
                "KLINIK_KAPALI");
        }

        bool musaitlikUygunMu = veteriner.Musaitlikler.Any(m =>
            m.Gun == dto.BaslangicZamani.DayOfWeek &&
            m.BaslangicSaati <= baslangicSaati &&
            m.BitisSaati >= bitisSaati);

        if (!musaitlikUygunMu)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                $"{veteriner.AdSoyad}, seçilen gün ve saat aralığında ({baslangicSaati:hh\\:mm} - {bitisSaati:hh\\:mm}) müsait değildir.",
                "VETERINER_MUSAIT_DEGIL");
        }

        // 3. Aktif randevularla ("Bekliyor" veya "Onaylandi") çakışma kontrolü
        bool cakisiyorMu = await _context.Randevular.AnyAsync(r =>
            r.VeterinerId == dto.VeterinerId &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
            r.BaslangicZamani < bitisZamani &&
            r.BitisZamani > dto.BaslangicZamani);

        if (cakisiyorMu)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                $"Seçilen saat aralığında ({dto.BaslangicZamani:dd.MM.yyyy HH:mm} - {bitisZamani:HH:mm}) veterinerin başka bir aktif randevusu bulunmaktadır.",
                "RANDEVU_CAKISMASI");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = dto.EvcilHayvanId,
            VeterinerId = dto.VeterinerId,
            HizmetId = dto.HizmetId,
            BaslangicZamani = dto.BaslangicZamani,
            BitisZamani = bitisZamani,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        var detay = MapToRandevuDetayDto(randevu, hayvan, veteriner, hizmet);
        return ServiceResult<RandevuDetayDto>.Success(detay, "Randevu talebiniz başarıyla oluşturuldu (Durum: Bekliyor).");
    }

    public async Task<ServiceResult<RandevuDetayDto>> RandevuOnaylaAsync(int randevuId, string userId, IEnumerable<string> roller)
    {
        var randevu = await RandevuYukleAsync(randevuId);
        if (randevu == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Randevu bulunamadı.", "RANDEVU_BULUNAMADI");
        }

        if (!YetkiliOnayciMi(randevu, userId, roller))
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Bu randevuyu onaylama yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                $"Sadece 'Bekliyor' durumundaki randevular onaylanabilir. Mevcut durum: {randevu.Durum}.",
                "GECERSIZ_DURUM_GECISI");
        }

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _context.SaveChangesAsync();

        return ServiceResult<RandevuDetayDto>.Success(
            MapToRandevuDetayDto(randevu, randevu.EvcilHayvan, randevu.Veteriner, randevu.Hizmet),
            "Randevu onaylandı.");
    }

    public async Task<ServiceResult<RandevuDetayDto>> RandevuReddetAsync(int randevuId, string userId, IEnumerable<string> roller, string? redNedeni = null)
    {
        var randevu = await RandevuYukleAsync(randevuId);
        if (randevu == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Randevu bulunamadı.", "RANDEVU_BULUNAMADI");
        }

        if (!YetkiliOnayciMi(randevu, userId, roller))
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Bu randevuyu reddetme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        if (randevu.Durum == RandevuDurumu.Tamamlandi)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Tamamlanmış bir randevu reddedilemez.",
                "GECERSIZ_DURUM_GECISI");
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        if (!string.IsNullOrWhiteSpace(redNedeni))
        {
            randevu.MuayeneNotu = redNedeni.Trim();
        }

        await _context.SaveChangesAsync();

        return ServiceResult<RandevuDetayDto>.Success(
            MapToRandevuDetayDto(randevu, randevu.EvcilHayvan, randevu.Veteriner, randevu.Hizmet),
            "Randevu reddedildi.");
    }

    public async Task<ServiceResult<RandevuDetayDto>> RandevuIptalEtAsync(int randevuId, string userId, IEnumerable<string> roller)
    {
        var randevu = await RandevuYukleAsync(randevuId);
        if (randevu == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Randevu bulunamadı.", "RANDEVU_BULUNAMADI");
        }

        if (!AdminMi(roller) && randevu.EvcilHayvan.SahipId != userId)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Bu randevuyu iptal etme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Yalnızca 'Bekliyor' durumundaki randevular iptal edilebilir.",
                "GECERSIZ_DURUM_GECISI");
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.MuayeneNotu = "Üye tarafından iptal edildi.";
        await _context.SaveChangesAsync();

        return ServiceResult<RandevuDetayDto>.Success(
            MapToRandevuDetayDto(randevu, randevu.EvcilHayvan, randevu.Veteriner, randevu.Hizmet),
            "Randevunuz iptal edildi.");
    }

    public async Task<ServiceResult<RandevuDetayDto>> RandevuTamamlaAsync(int randevuId, string? muayeneNotu, string userId, IEnumerable<string> roller)
    {
        var randevu = await RandevuYukleAsync(randevuId);
        if (randevu == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Randevu bulunamadı.", "RANDEVU_BULUNAMADI");
        }

        if (!YetkiliOnayciMi(randevu, userId, roller))
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Bu randevuyu tamamlama yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        if (randevu.Durum == RandevuDurumu.Reddedildi)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Reddedilmiş bir randevu tamamlanamaz.",
                "GECERSIZ_DURUM_GECISI");
        }

        randevu.Durum = RandevuDurumu.Tamamlandi;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
        {
            randevu.MuayeneNotu = muayeneNotu.Trim();
        }

        await _context.SaveChangesAsync();

        return ServiceResult<RandevuDetayDto>.Success(
            MapToRandevuDetayDto(randevu, randevu.EvcilHayvan, randevu.Veteriner, randevu.Hizmet),
            "Randevu tamamlandı ve muayene notu kaydedildi.");
    }

    public async Task<ServiceResult<List<RandevuDetayDto>>> RandevulariListeleAsync(string userId, IEnumerable<string> roller, RandevuDurumu? durum = null)
    {
        var query = _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (AdminMi(roller))
        {
            // Admin tüm randevuları görür
        }
        else if (VeterinerMi(roller))
        {
            query = query.Where(r => r.Veteriner.ApplicationUserId == userId);
        }
        else
        {
            query = query.Where(r => r.EvcilHayvan.SahipId == userId);
        }

        if (durum.HasValue)
        {
            query = query.Where(r => r.Durum == durum.Value);
        }

        var liste = await query
            .OrderByDescending(r => r.BaslangicZamani)
            .Select(r => new RandevuDetayDto
            {
                Id = r.Id,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAdi = r.EvcilHayvan.Ad,
                EvcilHayvanTur = r.EvcilHayvan.Tur,
                SahipId = r.EvcilHayvan.SahipId,
                SahipAdSoyad = (r.EvcilHayvan.Sahip.Ad + " " + r.EvcilHayvan.Sahip.Soyad).Trim(),
                VeterinerId = r.VeterinerId,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetId = r.HizmetId,
                HizmetAdi = r.Hizmet.Ad,
                SureDakika = r.Hizmet.SureDakika,
                BaslangicZamani = r.BaslangicZamani,
                BitisZamani = r.BitisZamani,
                Ucret = r.Ucret,
                Durum = r.Durum,
                MuayeneNotu = r.MuayeneNotu
            })
            .ToListAsync();

        return ServiceResult<List<RandevuDetayDto>>.Success(liste);
    }

    public async Task<ServiceResult<RandevuDetayDto>> RandevuDetayGetirAsync(int randevuId, string userId, IEnumerable<string> roller)
    {
        var randevu = await _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
        {
            return ServiceResult<RandevuDetayDto>.Fail("Randevu bulunamadı.", "RANDEVU_BULUNAMADI");
        }

        bool erisimVarMi =
            AdminMi(roller) ||
            (VeterinerMi(roller) && randevu.Veteriner.ApplicationUserId == userId) ||
            randevu.EvcilHayvan.SahipId == userId;

        if (!erisimVarMi)
        {
            return ServiceResult<RandevuDetayDto>.Fail(
                "Bu randevu kaydını görüntüleme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        return ServiceResult<RandevuDetayDto>.Success(
            MapToRandevuDetayDto(randevu, randevu.EvcilHayvan, randevu.Veteriner, randevu.Hizmet));
    }

    public async Task<ServiceResult<List<HizmetCiroRaporDto>>> HizmetCiroRaporuGetirAsync(
        DateTime? baslangicTarihi = null,
        DateTime? bitisTarihi = null,
        bool sadeceTamamlananlar = true)
    {
        var query = _context.Randevular
            .AsNoTracking()
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (sadeceTamamlananlar)
        {
            query = query.Where(r => r.Durum == RandevuDurumu.Tamamlandi);
        }
        else
        {
            query = query.Where(r => r.Durum == RandevuDurumu.Tamamlandi || r.Durum == RandevuDurumu.Onaylandi);
        }

        if (baslangicTarihi.HasValue)
        {
            query = query.Where(r => r.BaslangicZamani >= baslangicTarihi.Value.Date);
        }

        if (bitisTarihi.HasValue)
        {
            var bitisSonu = bitisTarihi.Value.Date.AddDays(1);
            query = query.Where(r => r.BaslangicZamani < bitisSonu);
        }

        var rapor = await query
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
            .Select(g => new HizmetCiroRaporDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.Ad,
                RandevuSayisi = g.Count(),
                ToplamCiro = g.Sum(x => x.Ucret)
            })
            .OrderByDescending(r => r.ToplamCiro)
            .ToListAsync();

        return ServiceResult<List<HizmetCiroRaporDto>>.Success(rapor);
    }

    private Task<Randevu?> RandevuYukleAsync(int randevuId) =>
        _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

    private static bool AdminMi(IEnumerable<string> roller) =>
        roller.Any(r => string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase));

    private static bool VeterinerMi(IEnumerable<string> roller) =>
        roller.Any(r => string.Equals(r, "Veteriner", StringComparison.OrdinalIgnoreCase));

    private static bool AdminVeyaVeterinerMi(IEnumerable<string> roller) =>
        AdminMi(roller) || VeterinerMi(roller);

    private static bool YetkiliOnayciMi(Randevu randevu, string userId, IEnumerable<string> roller) =>
        AdminMi(roller) || (VeterinerMi(roller) && randevu.Veteriner.ApplicationUserId == userId);

    private static RandevuDetayDto MapToRandevuDetayDto(Randevu r, EvcilHayvan hayvan, Veteriner veteriner, Hizmet hizmet) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvanAdi = hayvan.Ad,
        EvcilHayvanTur = hayvan.Tur,
        SahipId = hayvan.SahipId,
        SahipAdSoyad = hayvan.Sahip?.AdSoyad ?? string.Empty,
        VeterinerId = r.VeterinerId,
        VeterinerAdSoyad = veteriner.AdSoyad,
        HizmetId = r.HizmetId,
        HizmetAdi = hizmet.Ad,
        SureDakika = hizmet.SureDakika,
        BaslangicZamani = r.BaslangicZamani,
        BitisZamani = r.BitisZamani,
        Ucret = r.Ucret,
        Durum = r.Durum,
        MuayeneNotu = r.MuayeneNotu
    };
}
