using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.MigrateAsync();

            string[] roles = [AppRoles.Admin, AppRoles.Veteriner, AppRoles.Uye];
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            await EnsureUserAsync(
                userManager,
                email: "b241200025@sakarya.edu.tr",
                password: "sau",
                ad: "Osman Eren",
                soyad: "Saka",
                phoneNumber: "05550000001",
                role: AppRoles.Admin);

            // Tek klinik kaydını oluştur; eski isim kayıtlıysa SakaVet olarak güncelle.
            var mevcutKlinik = await context.Klinikler.FirstOrDefaultAsync();
            if (mevcutKlinik == null)
            {
                context.Klinikler.Add(new Klinik
                {
                    Ad = "SakaVet Veteriner Kliniği",
                    Adres = "Kemalpaşa Mah. Üniversite Cad. No:42 Serdivan / Sakarya",
                    Telefon = "0264 555 01 01",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(18, 0, 0)
                });
                await context.SaveChangesAsync();
            }
            else if (mevcutKlinik.Ad == "PatiDost Veteriner Kliniği")
            {
                mevcutKlinik.Ad = "SakaVet Veteriner Kliniği";
                await context.SaveChangesAsync();
            }

            if (!await context.Hizmetler.AnyAsync())
            {
                context.Hizmetler.AddRange(
                    new Hizmet
                    {
                        Ad = "Genel Muayene",
                        Aciklama = "Kapsamlı fiziksel muayene ve sağlık değerlendirmesi",
                        SureDakika = 30,
                        Ucret = 500m,
                        AktifMi = true
                    },
                    new Hizmet
                    {
                        Ad = "Karma Aşı",
                        Aciklama = "Kedi ve köpekler için koruyucu karma aşı uygulaması",
                        SureDakika = 20,
                        Ucret = 650m,
                        AktifMi = true
                    },
                    new Hizmet
                    {
                        Ad = "Kuduz Aşısı",
                        Aciklama = "Yıllık zorunlu kuduz aşısı ve karne işlenmesi",
                        SureDakika = 15,
                        Ucret = 450m,
                        AktifMi = true
                    },
                    new Hizmet
                    {
                        Ad = "Diş Taşı Temizliği",
                        Aciklama = "Ultrasonik cihaz ile ağız ve diş bakımı",
                        SureDakika = 45,
                        Ucret = 1200m,
                        AktifMi = true
                    },
                    new Hizmet
                    {
                        Ad = "Kısırlaştırma Operasyonu",
                        Aciklama = "Cerrahi sterilizasyon operasyonu ve kontrol",
                        SureDakika = 60,
                        Ucret = 3500m,
                        AktifMi = true
                    }
                );
                await context.SaveChangesAsync();
            }

            // Örnek veteriner hekim hesapları ve çalışma saatleri yalnızca ilk kurulumda oluşturulur.
            if (!await context.Veterinerler.AnyAsync())
            {
                var vetUser1 = await EnsureUserAsync(
                    userManager,
                    email: "dr.ayse@veterinerklinik.com",
                    password: "sau",
                    ad: "Ayşe",
                    soyad: "Yılmaz",
                    phoneNumber: "05550000002",
                    role: AppRoles.Veteriner);

                var vetUser2 = await EnsureUserAsync(
                    userManager,
                    email: "dr.mehmet@veterinerklinik.com",
                    password: "sau",
                    ad: "Mehmet",
                    soyad: "Demir",
                    phoneNumber: "05550000003",
                    role: AppRoles.Veteriner);

                var hizmetler = await context.Hizmetler.ToDictionaryAsync(h => h.Ad, h => h.Id);

                var vet1 = new Veteriner
                {
                    UserId = vetUser1.Id,
                    UzmanlikAlani = "Dahiliye ve Koruyucu Hekimlik",
                    Biyografi = "Kedi ve köpeklerde iç hastalıkları, aşılama programları ve rutin kontroller konusunda deneyimli.",
                    AktifMi = true
                };

                var vet2 = new Veteriner
                {
                    UserId = vetUser2.Id,
                    UzmanlikAlani = "Cerrahi ve Ağız Sağlığı",
                    Biyografi = "Yumuşak doku cerrahisi, kısırlaştırma ve diş sağlığı uygulamalarında uzman.",
                    AktifMi = true
                };

                context.Veterinerler.AddRange(vet1, vet2);
                await context.SaveChangesAsync();

                AddVeterinerHizmetleri(context, vet1.Id, hizmetler, ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı"]);
                AddVeterinerHizmetleri(context, vet2.Id, hizmetler, ["Genel Muayene", "Diş Taşı Temizliği", "Kısırlaştırma Operasyonu"]);

                DayOfWeek[] haftaIci = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
                DayOfWeek[] altiGun = [.. haftaIci, DayOfWeek.Saturday];

                AddMusaitlikler(context, vet1.Id, haftaIci, new TimeSpan(9, 0, 0), new TimeSpan(17, 0, 0));
                AddMusaitlikler(context, vet2.Id, altiGun, new TimeSpan(10, 0, 0), new TimeSpan(18, 0, 0));

                await context.SaveChangesAsync();
            }

            // Örnek üye ve evcil hayvan kayıtları yalnızca ilk kurulumda oluşturulur.
            if (!await context.EvcilHayvanlar.AnyAsync())
            {
                var memberUser1 = await EnsureUserAsync(
                    userManager,
                    email: "uye@veterinerklinik.com",
                    password: "sau",
                    ad: "Zeynep",
                    soyad: "Kaya",
                    phoneNumber: "05550000004",
                    role: AppRoles.Uye);

                var memberUser2 = await EnsureUserAsync(
                    userManager,
                    email: "uye2@veterinerklinik.com",
                    password: "sau",
                    ad: "Mert",
                    soyad: "Arslan",
                    phoneNumber: "05550000005",
                    role: AppRoles.Uye);

                var pet1 = new EvcilHayvan
                {
                    SahipId = memberUser1.Id,
                    Ad = "Pamuk",
                    Tur = "Kedi",
                    Irk = "Tekir",
                    DogumTarihi = new DateTime(2023, 5, 10),
                    Kilo = 4.2m
                };

                var pet2 = new EvcilHayvan
                {
                    SahipId = memberUser1.Id,
                    Ad = "Karabaş",
                    Tur = "Köpek",
                    Irk = "Golden Retriever",
                    DogumTarihi = new DateTime(2022, 3, 18),
                    Kilo = 28.5m
                };

                var pet3 = new EvcilHayvan
                {
                    SahipId = memberUser2.Id,
                    Ad = "Maviş",
                    Tur = "Kuş",
                    Irk = "Muhabbet Kuşu",
                    DogumTarihi = new DateTime(2024, 8, 2),
                    Kilo = 0.08m
                };

                var pet4 = new EvcilHayvan
                {
                    SahipId = memberUser2.Id,
                    Ad = "Tarçın",
                    Tur = "Tavşan",
                    Irk = "Hollanda Lop",
                    DogumTarihi = new DateTime(2024, 1, 20),
                    Kilo = 1.9m
                };

                var pet5 = new EvcilHayvan
                {
                    SahipId = memberUser2.Id,
                    Ad = "Duman",
                    Tur = "Kedi",
                    Irk = "British Shorthair",
                    DogumTarihi = new DateTime(2021, 11, 5),
                    Kilo = 5.4m
                };

                context.EvcilHayvanlar.AddRange(pet1, pet2, pet3, pet4, pet5);
                await context.SaveChangesAsync();

                context.AsiKayitlari.AddRange(
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet1.Id,
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = DateTime.Today.AddMonths(-6),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                        Aciklama = "İlk yıllık karma aşı tamamlandı."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet2.Id,
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-11),
                        SonrakiDozTarihi = DateTime.Today.AddDays(15),
                        Aciklama = "Yaklaşan yıllık tekrar dozu."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet5.Id,
                        AsiAdi = "Lösemi Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-10),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(2),
                        Aciklama = "Genel kontrol ile birlikte uygulandı."
                    }
                );
                await context.SaveChangesAsync();
            }

            // Örnek randevular yalnızca ilk kurulumda (tablo boşken) oluşturulur.
            if (!await context.Randevular.AnyAsync())
            {
                var ilkVeteriner = await context.Veterinerler.OrderBy(v => v.Id).FirstOrDefaultAsync();
                var genelMuayene = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Genel Muayene");
                var karmaAsi = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Karma Aşı");
                var ilkHayvanlar = await context.EvcilHayvanlar.OrderBy(e => e.Id).Take(2).ToListAsync();

                if (ilkVeteriner != null && genelMuayene != null && ilkHayvanlar.Count > 0)
                {
                    // Önümüzdeki ilk hafta içi günü bul.
                    var gelecekIsGunu = DateTime.Today.AddDays(1);
                    while (gelecekIsGunu.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    {
                        gelecekIsGunu = gelecekIsGunu.AddDays(1);
                    }

                    var gecmisBaslangic = DateTime.Today.AddDays(-7).AddHours(10);
                    context.Randevular.Add(new Randevu
                    {
                        EvcilHayvanId = ilkHayvanlar[0].Id,
                        VeterinerId = ilkVeteriner.Id,
                        HizmetId = genelMuayene.Id,
                        BaslangicTarihiSaati = gecmisBaslangic,
                        BitisTarihiSaati = gecmisBaslangic.AddMinutes(genelMuayene.SureDakika),
                        Ucret = genelMuayene.Ucret,
                        Durum = RandevuDurumu.Tamamlandi,
                        SikayetNotu = "Rutin yıllık kontrol.",
                        MuayeneNotu = "Genel sağlık durumu iyi, kilo normal aralıkta. 6 ay sonra tekrar kontrol önerildi."
                    });

                    var onayliBaslangic = gelecekIsGunu.AddHours(10);
                    context.Randevular.Add(new Randevu
                    {
                        EvcilHayvanId = ilkHayvanlar[0].Id,
                        VeterinerId = ilkVeteriner.Id,
                        HizmetId = karmaAsi?.Id ?? genelMuayene.Id,
                        BaslangicTarihiSaati = onayliBaslangic,
                        BitisTarihiSaati = onayliBaslangic.AddMinutes(karmaAsi?.SureDakika ?? genelMuayene.SureDakika),
                        Ucret = karmaAsi?.Ucret ?? genelMuayene.Ucret,
                        Durum = RandevuDurumu.Onaylandi,
                        SikayetNotu = "Aşı takibi randevusu."
                    });

                    if (ilkHayvanlar.Count > 1)
                    {
                        var bekleyenBaslangic = gelecekIsGunu.AddHours(11);
                        context.Randevular.Add(new Randevu
                        {
                            EvcilHayvanId = ilkHayvanlar[1].Id,
                            VeterinerId = ilkVeteriner.Id,
                            HizmetId = genelMuayene.Id,
                            BaslangicTarihiSaati = bekleyenBaslangic,
                            BitisTarihiSaati = bekleyenBaslangic.AddMinutes(genelMuayene.SureDakika),
                            Ucret = genelMuayene.Ucret,
                            Durum = RandevuDurumu.Bekliyor,
                            SikayetNotu = "İştahsızlık ve halsizlik şikayeti."
                        });
                    }

                    await context.SaveChangesAsync();
                }
            }
        }

        private static async Task<ApplicationUser> EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string ad,
            string soyad,
            string phoneNumber,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    Ad = ad,
                    Soyad = soyad,
                    PhoneNumber = phoneNumber,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Seed kullanıcısı oluşturulamadı ({email}): {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }

        private static void AddVeterinerHizmetleri(
            ApplicationDbContext context,
            int veterinerId,
            IReadOnlyDictionary<string, int> hizmetler,
            IEnumerable<string> hizmetAdlari)
        {
            foreach (var ad in hizmetAdlari)
            {
                if (hizmetler.TryGetValue(ad, out var hizmetId))
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = veterinerId,
                        HizmetId = hizmetId
                    });
                }
            }
        }

        private static void AddMusaitlikler(
            ApplicationDbContext context,
            int veterinerId,
            IEnumerable<DayOfWeek> gunler,
            TimeSpan baslangic,
            TimeSpan bitis)
        {
            foreach (var gun in gunler)
            {
                context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = veterinerId,
                    Gun = gun,
                    BaslangicSaati = baslangic,
                    BitisSaati = bitis,
                    MusaitMi = true
                });
            }
        }
    }
}
