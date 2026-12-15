using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.McpApiKey)
            .IsUnique();

        // Decimal alanlar için hassasiyet (precision) ayarları
        builder.Entity<Hizmet>()
            .Property(h => h.Ucret)
            .HasPrecision(18, 2);

        builder.Entity<Randevu>()
            .Property(r => r.Ucret)
            .HasPrecision(18, 2);

        // Veteriner - ApplicationUser (1-1 ilişki)
        builder.Entity<Veteriner>()
            .HasOne(v => v.ApplicationUser)
            .WithOne(u => u.VeterinerProfili)
            .HasForeignKey<Veteriner>(v => v.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veteriner>()
            .HasIndex(v => v.ApplicationUserId)
            .IsUnique();

        // Klinik - Veteriner (1-N ilişki)
        builder.Entity<Veteriner>()
            .HasOne(v => v.Klinik)
            .WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        // Klinik - Hizmet (1-N ilişki)
        builder.Entity<Hizmet>()
            .HasOne(h => h.Klinik)
            .WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner - Hizmet (N-N Çoka-Çok ilişki, döngüsel silme hatasını önlemek için Restrict)
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity<Dictionary<string, object>>(
                "VeterinerHizmetler",
                j => j.HasOne<Hizmet>()
                    .WithMany()
                    .HasForeignKey("HizmetId")
                    .OnDelete(DeleteBehavior.Restrict),
                j => j.HasOne<Veteriner>()
                    .WithMany()
                    .HasForeignKey("VeterinerId")
                    .OnDelete(DeleteBehavior.Restrict));

        // Veteriner - VeterinerMusaitlik (1-N ilişki)
        builder.Entity<VeterinerMusaitlik>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.Musaitlikler)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinerMusaitlik>()
            .HasIndex(m => new { m.VeterinerId, m.Gun });

        // ApplicationUser (Sahip) - EvcilHayvan (1-N ilişki)
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        // EvcilHayvan - AsiKaydi (1-N ilişki)
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevu ilişkileri (SQL Server çoklu cascade yolunu ve veri kaybını önlemek için Restrict)
        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani });
    }
}
