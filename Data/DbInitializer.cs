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
                Telefon = "0500 000 00 00"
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
    }
}
