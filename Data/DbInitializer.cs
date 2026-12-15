using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        // 1. Rolleri oluştur
        string[] roller = ["Admin", "Veteriner", "Uye"];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // 2. Varsayılan Admin kullanıcısını oluştur ve "Admin" rolüne ata
        const string adminEmail = "b241200055@sakarya.edu.tr";
        const string adminSifre = "sau";

        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                Ad = "Burak",
                Soyad = "Özgen",
                Telefon = "0500 000 00 00",
                McpApiKey = "vet-admin-key-2026"
            };

            var createResult = await userManager.CreateAsync(adminUser, adminSifre);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Varsayılan Admin kullanıcısı oluşturulamadı: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        if (string.IsNullOrEmpty(adminUser.McpApiKey))
        {
            adminUser.McpApiKey = "vet-admin-key-2026";
            await userManager.UpdateAsync(adminUser);
        }

        // 3. Örnek Klinik ve Temel Hizmetleri ekle
        if (!await context.Klinikler.AnyAsync())
        {
            var ornekKlinik = new Klinik
            {
                Ad = "Sakarya Pati Veteriner Kliniği",
                Adres = "Kemalpaşa Mah. Üniversite Cad. No:15, Serdivan / Sakarya",
                Telefon = "0264 555 00 54",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };

            context.Klinikler.Add(ornekKlinik);
            await context.SaveChangesAsync();

            var temelHizmetler = new List<Hizmet>
            {
                new()
                {
                    KlinikId = ornekKlinik.Id,
                    Ad = "Genel Muayene",
                    Aciklama = "Evcil hayvanlar için kapsamlı fiziksel muayene ve genel sağlık kontrolü.",
                    SureDakika = 30,
                    Ucret = 750.00m
                },
                new()
                {
                    KlinikId = ornekKlinik.Id,
                    Ad = "Karma Aşı",
                    Aciklama = "Kedi ve köpekler için koruyucu karma aşı uygulaması ve aşı karnesi kaydı.",
                    SureDakika = 20,
                    Ucret = 950.00m
                },
                new()
                {
                    KlinikId = ornekKlinik.Id,
                    Ad = "Kısırlaştırma",
                    Aciklama = "Steril ameliyathane koşullarında operasyon ve operasyon sonrası kontrol.",
                    SureDakika = 90,
                    Ucret = 4500.00m
                }
            };

            context.Hizmetler.AddRange(temelHizmetler);
            await context.SaveChangesAsync();
        }

        // 4. Örnek Veteriner hesabı, hizmet eşleşmeleri ve hafta içi müsaitlik saatleri
        if (!await context.Veterinerler.AnyAsync())
        {
            var klinik = await context.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
            if (klinik != null)
            {
                const string vetEmail = "veteriner@sakarya.edu.tr";
                const string vetSifre = "sau";

                var vetUser = await userManager.FindByEmailAsync(vetEmail);
                if (vetUser == null)
                {
                    vetUser = new ApplicationUser
                    {
                        UserName = vetEmail,
                        Email = vetEmail,
                        EmailConfirmed = true,
                        Ad = "Ayşe",
                        Soyad = "Demir",
                        Telefon = "0500 111 22 33",
                        McpApiKey = "vet-doktor-key-2026"
                    };

                    var vetCreateResult = await userManager.CreateAsync(vetUser, vetSifre);
                    if (!vetCreateResult.Succeeded)
                    {
                        var errors = string.Join(", ", vetCreateResult.Errors.Select(e => e.Description));
                        throw new InvalidOperationException($"Varsayılan Veteriner kullanıcısı oluşturulamadı: {errors}");
                    }
                }

                if (!await userManager.IsInRoleAsync(vetUser, "Veteriner"))
                {
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
                }

                var ilkIkiHizmet = await context.Hizmetler
                    .Where(h => h.KlinikId == klinik.Id)
                    .OrderBy(h => h.Id)
                    .Take(2)
                    .ToListAsync();

                var ornekVeteriner = new Veteriner
                {
                    ApplicationUserId = vetUser.Id,
                    KlinikId = klinik.Id,
                    AdSoyad = "Dr. Ayşe Demir",
                    UzmanlikAlani = "Küçük Hayvan & İç Hastalıkları",
                    Hizmetler = ilkIkiHizmet
                };

                context.Veterinerler.Add(ornekVeteriner);
                await context.SaveChangesAsync();

                DayOfWeek[] haftaIciGunler =
                [
                    DayOfWeek.Monday,
                    DayOfWeek.Tuesday,
                    DayOfWeek.Wednesday,
                    DayOfWeek.Thursday,
                    DayOfWeek.Friday
                ];

                var musaitlikler = haftaIciGunler.Select(gun => new VeterinerMusaitlik
                {
                    VeterinerId = ornekVeteriner.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                }).ToList();

                context.VeterinerMusaitlikler.AddRange(musaitlikler);
                await context.SaveChangesAsync();
            }
        }

        // 5. Örnek Üye hesabı, evcil hayvanı ("Pamuk") ve geçmiş + yaklaşan aşı kayıtları
        if (!await context.EvcilHayvanlar.AnyAsync())
        {
            const string uyeEmail = "uye@sakarya.edu.tr";
            const string uyeSifre = "sau";

            var uyeUser = await userManager.FindByEmailAsync(uyeEmail);
            if (uyeUser == null)
            {
                uyeUser = new ApplicationUser
                {
                    UserName = uyeEmail,
                    Email = uyeEmail,
                    EmailConfirmed = true,
                    Ad = "Zeynep",
                    Soyad = "Kaya",
                    Telefon = "0500 222 33 44",
                    McpApiKey = "vet-uye-key-2026"
                };

                var uyeCreateResult = await userManager.CreateAsync(uyeUser, uyeSifre);
                if (!uyeCreateResult.Succeeded)
                {
                    var errors = string.Join(", ", uyeCreateResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Varsayılan Üye kullanıcısı oluşturulamadı: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(uyeUser, "Uye"))
            {
                await userManager.AddToRoleAsync(uyeUser, "Uye");
            }

            var ornekHayvan = new EvcilHayvan
            {
                SahipId = uyeUser.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = DateTime.Today.AddYears(-2),
                Kilo = 4.2
            };

            context.EvcilHayvanlar.Add(ornekHayvan);
            await context.SaveChangesAsync();

            var ornekAsilar = new List<AsiKaydi>
            {
                new()
                {
                    EvcilHayvanId = ornekHayvan.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = DateTime.Today.AddMonths(-6),
                    SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                    Notlar = "İlk yıllık kuduz aşısı sorunsuz uygulandı."
                },
                new()
                {
                    EvcilHayvanId = ornekHayvan.Id,
                    AsiAdi = "Karma Aşı (FVRCP)",
                    YapildigiTarih = DateTime.Today.AddMonths(-11),
                    SonrakiDozTarihi = DateTime.Today.AddDays(10),
                    Notlar = "Hatırlatma dozu yaklaşıyor."
                }
            };

            context.AsiKayitlari.AddRange(ornekAsilar);
            await context.SaveChangesAsync();
        }
    }
}
