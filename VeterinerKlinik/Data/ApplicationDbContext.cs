using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Klinik> Klinikler => Set<Klinik>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler => Set<VeterinerMusaitlik>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Veteriner>(entity =>
            {
                entity.HasIndex(v => v.UserId).IsUnique();
                entity.HasOne(v => v.User)
                      .WithOne(u => u.VeterinerProfili)
                      .HasForeignKey<Veteriner>(v => v.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<EvcilHayvan>(entity =>
            {
                entity.HasOne(e => e.Sahip)
                      .WithMany(u => u.EvcilHayvanlar)
                      .HasForeignKey(e => e.SahipId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<VeterinerHizmet>(entity =>
            {
                entity.HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

                entity.HasOne(vh => vh.Veteriner)
                      .WithMany(v => v.VeterinerHizmetler)
                      .HasForeignKey(vh => vh.VeterinerId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(vh => vh.Hizmet)
                      .WithMany(h => h.VeterinerHizmetler)
                      .HasForeignKey(vh => vh.HizmetId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<VeterinerMusaitlik>(entity =>
            {
                entity.HasOne(m => m.Veteriner)
                      .WithMany(v => v.Musaitlikler)
                      .HasForeignKey(m => m.VeterinerId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<AsiKaydi>(entity =>
            {
                entity.HasOne(a => a.EvcilHayvan)
                      .WithMany(e => e.AsiKayitlari)
                      .HasForeignKey(a => a.EvcilHayvanId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Randevu>(entity =>
            {
                entity.HasIndex(r => new { r.VeterinerId, r.BaslangicTarihiSaati, r.BitisTarihiSaati });

                entity.HasOne(r => r.EvcilHayvan)
                      .WithMany(e => e.Randevular)
                      .HasForeignKey(r => r.EvcilHayvanId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Veteriner)
                      .WithMany(v => v.Randevular)
                      .HasForeignKey(r => r.VeterinerId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Hizmet)
                      .WithMany(h => h.Randevular)
                      .HasForeignKey(r => r.HizmetId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
