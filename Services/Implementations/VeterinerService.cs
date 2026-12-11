using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.Enums;
using VeterinerKlinikSistemi.Services.Interfaces;

namespace VeterinerKlinikSistemi.Services.Implementations;

public class VeterinerService : IVeterinerService
{
    private readonly ApplicationDbContext _context;

    public VeterinerService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<VeterinerDto>>> VeterinerleriListeleAsync(string? uzmanlikAlani = null, int? hizmetId = null)
    {
        var query = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlikAlani))
        {
            var filtre = uzmanlikAlani.Trim().ToLower();
            query = query.Where(v => v.UzmanlikAlani.ToLower().Contains(filtre));
        }

        if (hizmetId.HasValue)
        {
            query = query.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
        }

        var veterinerler = await query
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                ApplicationUserId = v.ApplicationUserId,
                KlinikId = v.KlinikId,
                KlinikAdi = v.Klinik.Ad,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList(),
                HizmetAdlari = v.Hizmetler.Select(h => h.Ad).ToList()
            })
            .ToListAsync();

        return ServiceResult<List<VeterinerDto>>.Success(veterinerler);
    }

    public async Task<ServiceResult<VeterinerDto>> VeterinerGetirByIdAsync(int id)
    {
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return ServiceResult<VeterinerDto>.Fail("Veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        return ServiceResult<VeterinerDto>.Success(MapToVeterinerDto(veteriner));
    }

    public async Task<ServiceResult<VeterinerDto>> VeterinerGetirByUserIdAsync(string applicationUserId)
    {
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.ApplicationUserId == applicationUserId);

        if (veteriner == null)
        {
            return ServiceResult<VeterinerDto>.Fail("Kullanıcıya bağlı veteriner profili bulunamadı.", "VETERINER_BULUNAMADI");
        }

        return ServiceResult<VeterinerDto>.Success(MapToVeterinerDto(veteriner));
    }

    public async Task<ServiceResult<VeterinerDto>> VeterinerEkleAsync(VeterinerDto dto)
    {
        bool kullaniciVarMi = await _context.Users.AnyAsync(u => u.Id == dto.ApplicationUserId);
        if (!kullaniciVarMi)
        {
            return ServiceResult<VeterinerDto>.Fail("Belirtilen kullanıcı hesabı bulunamadı.", "KULLANICI_BULUNAMADI");
        }

        bool zatenVeterinerMi = await _context.Veterinerler.AnyAsync(v => v.ApplicationUserId == dto.ApplicationUserId);
        if (zatenVeterinerMi)
        {
            return ServiceResult<VeterinerDto>.Fail("Bu kullanıcı zaten bir veteriner profiline sahip.", "MUKERRER_VETERINER");
        }

        var klinik = await _context.Klinikler.FindAsync(dto.KlinikId);
        if (klinik == null)
        {
            return ServiceResult<VeterinerDto>.Fail("Belirtilen klinik bulunamadı.", "KLINIK_BULUNAMADI");
        }

        var hizmetler = await _context.Hizmetler
            .Where(h => dto.HizmetIdleri.Contains(h.Id))
            .ToListAsync();

        var veteriner = new Veteriner
        {
            ApplicationUserId = dto.ApplicationUserId,
            KlinikId = dto.KlinikId,
            AdSoyad = dto.AdSoyad.Trim(),
            UzmanlikAlani = dto.UzmanlikAlani.Trim(),
            Hizmetler = hizmetler
        };

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        veteriner.Klinik = klinik;
        return ServiceResult<VeterinerDto>.Success(MapToVeterinerDto(veteriner), "Veteriner başarıyla eklendi.");
    }

    public async Task<ServiceResult<VeterinerDto>> VeterinerGuncelleAsync(VeterinerDto dto)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == dto.Id);

        if (veteriner == null)
        {
            return ServiceResult<VeterinerDto>.Fail("Güncellenecek veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        var klinik = await _context.Klinikler.FindAsync(dto.KlinikId);
        if (klinik == null)
        {
            return ServiceResult<VeterinerDto>.Fail("Belirtilen klinik bulunamadı.", "KLINIK_BULUNAMADI");
        }

        veteriner.KlinikId = dto.KlinikId;
        veteriner.AdSoyad = dto.AdSoyad.Trim();
        veteriner.UzmanlikAlani = dto.UzmanlikAlani.Trim();

        var secilenHizmetler = await _context.Hizmetler
            .Where(h => dto.HizmetIdleri.Contains(h.Id))
            .ToListAsync();

        veteriner.Hizmetler.Clear();
        foreach (var hizmet in secilenHizmetler)
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        await _context.SaveChangesAsync();

        veteriner.Klinik = klinik;
        return ServiceResult<VeterinerDto>.Success(MapToVeterinerDto(veteriner), "Veteriner bilgileri güncellendi.");
    }

    public async Task<ServiceResult<bool>> VeterinerSilAsync(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return ServiceResult<bool>.Fail("Silinecek veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        bool randevuVarMi = await _context.Randevular.AnyAsync(r => r.VeterinerId == id);
        if (randevuVarMi)
        {
            return ServiceResult<bool>.Fail(
                "Bu veterinere ait randevu kayıtları bulunduğu için silinemez.",
                "VETERINER_ILISKILI_KAYIT");
        }

        veteriner.Hizmetler.Clear();
        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true, "Veteriner başarıyla silindi.");
    }

    public async Task<ServiceResult<bool>> HizmetEsleAsync(int veterinerId, List<int> hizmetIdleri)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner == null)
        {
            return ServiceResult<bool>.Fail("Veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        var hizmetler = await _context.Hizmetler
            .Where(h => hizmetIdleri.Contains(h.Id))
            .ToListAsync();

        veteriner.Hizmetler.Clear();
        foreach (var hizmet in hizmetler)
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true, "Veteriner hizmet eşleştirmesi güncellendi.");
    }

    public async Task<ServiceResult<List<VeterinerMusaitlikDto>>> MusaitlikleriGetirAsync(int veterinerId)
    {
        bool veterinerVarMi = await _context.Veterinerler.AnyAsync(v => v.Id == veterinerId);
        if (!veterinerVarMi)
        {
            return ServiceResult<List<VeterinerMusaitlikDto>>.Fail("Veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        var musaitlikler = await _context.VeterinerMusaitlikler
            .AsNoTracking()
            .Include(m => m.Veteriner)
            .Where(m => m.VeterinerId == veterinerId)
            .OrderBy(m => m.Gun)
            .ThenBy(m => m.BaslangicSaati)
            .Select(m => new VeterinerMusaitlikDto
            {
                Id = m.Id,
                VeterinerId = m.VeterinerId,
                VeterinerAdSoyad = m.Veteriner.AdSoyad,
                Gun = m.Gun,
                BaslangicSaati = m.BaslangicSaati,
                BitisSaati = m.BitisSaati
            })
            .ToListAsync();

        return ServiceResult<List<VeterinerMusaitlikDto>>.Success(musaitlikler);
    }

    public async Task<ServiceResult<VeterinerMusaitlikDto>> MusaitlikEkleAsync(VeterinerMusaitlikDto dto)
    {
        if (dto.BaslangicSaati >= dto.BitisSaati)
        {
            return ServiceResult<VeterinerMusaitlikDto>.Fail(
                "Başlangıç saati bitiş saatinden önce olmalıdır.",
                "GECERSIZ_SAAT_ARALIGI");
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);

        if (veteriner == null)
        {
            return ServiceResult<VeterinerMusaitlikDto>.Fail("Veteriner bulunamadı.", "VETERINER_BULUNAMADI");
        }

        if (dto.BaslangicSaati < veteriner.Klinik.AcilisSaati || dto.BitisSaati > veteriner.Klinik.KapanisSaati)
        {
            return ServiceResult<VeterinerMusaitlikDto>.Fail(
                $"Müsaitlik saatleri klinik çalışma saatleri ({veteriner.Klinik.AcilisSaati:hh\\:mm} - {veteriner.Klinik.KapanisSaati:hh\\:mm}) içinde olmalıdır.",
                "KLINIK_SAATI_DISINDA");
        }

        bool cakisanMusaitlik = await _context.VeterinerMusaitlikler.AnyAsync(m =>
            m.VeterinerId == dto.VeterinerId &&
            m.Gun == dto.Gun &&
            m.BaslangicSaati < dto.BitisSaati &&
            m.BitisSaati > dto.BaslangicSaati);

        if (cakisanMusaitlik)
        {
            return ServiceResult<VeterinerMusaitlikDto>.Fail(
                "Bu gün ve saat aralığında veterinerin çakışan başka bir müsaitlik kaydı bulunmaktadır.",
                "MUSAITLIK_CAKISMASI");
        }

        var musaitlik = new VeterinerMusaitlik
        {
            VeterinerId = dto.VeterinerId,
            Gun = dto.Gun,
            BaslangicSaati = dto.BaslangicSaati,
            BitisSaati = dto.BitisSaati
        };

        _context.VeterinerMusaitlikler.Add(musaitlik);
        await _context.SaveChangesAsync();

        dto.Id = musaitlik.Id;
        dto.VeterinerAdSoyad = veteriner.AdSoyad;
        return ServiceResult<VeterinerMusaitlikDto>.Success(dto, "Müsaitlik kaydı eklendi.");
    }

    public async Task<ServiceResult<bool>> MusaitlikSilAsync(int musaitlikId, int? beklenenVeterinerId = null)
    {
        var musaitlik = await _context.VeterinerMusaitlikler.FindAsync(musaitlikId);
        if (musaitlik == null)
        {
            return ServiceResult<bool>.Fail("Silinecek müsaitlik kaydı bulunamadı.", "MUSAITLIK_BULUNAMADI");
        }

        if (beklenenVeterinerId.HasValue && musaitlik.VeterinerId != beklenenVeterinerId.Value)
        {
            return ServiceResult<bool>.Fail(
                "Başka bir veterinere ait müsaitlik kaydını silme yetkiniz bulunmamaktadır.",
                "YETKISIZ_ERISIM");
        }

        _context.VeterinerMusaitlikler.Remove(musaitlik);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Success(true, "Müsaitlik kaydı silindi.");
    }

    public async Task<ServiceResult<List<UygunSaatDto>>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null)
    {
        var secilenTarih = tarih.Date;
        if (secilenTarih < DateTime.Today)
        {
            return ServiceResult<List<UygunSaatDto>>.Fail(
                "Geçmiş bir tarih için uygun saat sorgulanamaz.",
                "GECERSIZ_TARIH");
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
        {
            return ServiceResult<List<UygunSaatDto>>.Fail("Belirtilen hizmet bulunamadı.", "HIZMET_BULUNAMADI");
        }

        var vetQuery = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        if (veterinerId.HasValue)
        {
            vetQuery = vetQuery.Where(v => v.Id == veterinerId.Value);
        }

        var veterinerler = await vetQuery.ToListAsync();
        if (veterinerler.Count == 0)
        {
            return ServiceResult<List<UygunSaatDto>>.Success(
                new List<UygunSaatDto>(),
                "Seçilen hizmeti verebilen uygun veteriner bulunamadı.");
        }

        var vetIdleri = veterinerler.Select(v => v.Id).ToList();
        var ertesiGun = secilenTarih.AddDays(1);

        var aktifRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r =>
                vetIdleri.Contains(r.VeterinerId) &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
                r.BaslangicZamani < ertesiGun &&
                r.BitisZamani > secilenTarih)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var slotSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);
        var uygunSlotlar = new List<UygunSaatDto>();
        var suAn = DateTime.Now;

        foreach (var vet in veterinerler)
        {
            var gunMusaitlikleri = vet.Musaitlikler
                .Where(m => m.Gun == secilenTarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);

            var vetRandevulari = aktifRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            foreach (var musaitlik in gunMusaitlikleri)
            {
                // Klinik açılış/kapanış saatleri ile veteriner müsaitliğinin kesişimini al
                var pencereBaslangic = musaitlik.BaslangicSaati > hizmet.Klinik.AcilisSaati
                    ? musaitlik.BaslangicSaati
                    : hizmet.Klinik.AcilisSaati;

                var pencereBitis = musaitlik.BitisSaati < hizmet.Klinik.KapanisSaati
                    ? musaitlik.BitisSaati
                    : hizmet.Klinik.KapanisSaati;

                var slotBaslangic = pencereBaslangic;
                while (slotBaslangic + slotSuresi <= pencereBitis)
                {
                    var slotBitis = slotBaslangic + slotSuresi;
                    var slotBaslangicZamani = secilenTarih + slotBaslangic;
                    var slotBitisZamani = secilenTarih + slotBitis;

                    bool gecmisSaatMi = secilenTarih == DateTime.Today && slotBaslangicZamani <= suAn;
                    bool cakisiyorMu = vetRandevulari.Any(r =>
                        r.BaslangicZamani < slotBitisZamani &&
                        r.BitisZamani > slotBaslangicZamani);

                    if (!gecmisSaatMi && !cakisiyorMu)
                    {
                        uygunSlotlar.Add(new UygunSaatDto
                        {
                            VeterinerId = vet.Id,
                            VeterinerAdSoyad = vet.AdSoyad,
                            UzmanlikAlani = vet.UzmanlikAlani,
                            HizmetId = hizmet.Id,
                            HizmetAdi = hizmet.Ad,
                            Tarih = secilenTarih,
                            BaslangicSaati = slotBaslangic,
                            BitisSaati = slotBitis,
                            BaslangicZamani = slotBaslangicZamani,
                            BitisZamani = slotBitisZamani
                        });
                    }

                    slotBaslangic = slotBitis;
                }
            }
        }

        var siraliSlotlar = uygunSlotlar
            .OrderBy(s => s.BaslangicSaati)
            .ThenBy(s => s.VeterinerAdSoyad)
            .ToList();

        return ServiceResult<List<UygunSaatDto>>.Success(siraliSlotlar);
    }

    private static VeterinerDto MapToVeterinerDto(Veteriner v) => new()
    {
        Id = v.Id,
        ApplicationUserId = v.ApplicationUserId,
        KlinikId = v.KlinikId,
        KlinikAdi = v.Klinik?.Ad,
        AdSoyad = v.AdSoyad,
        UzmanlikAlani = v.UzmanlikAlani,
        HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList(),
        HizmetAdlari = v.Hizmetler.Select(h => h.Ad).ToList()
    };
}
