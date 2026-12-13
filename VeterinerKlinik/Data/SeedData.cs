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

            // Temel hizmet kayıtları yalnızca ilk kurulumda oluşturulur.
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
                var vetUser1 = await EnsureUserAsync(userManager, "dr.ayse@veterinerklinik.com", "sau", "Ayşe", "Yılmaz", "05550000002", AppRoles.Veteriner);
                var vetUser2 = await EnsureUserAsync(userManager, "dr.mehmet@veterinerklinik.com", "sau", "Mehmet", "Demir", "05550000003", AppRoles.Veteriner);
                var vetUser3 = await EnsureUserAsync(userManager, "dr.selin@veterinerklinik.com", "sau", "Selin", "Öztürk", "05550000006", AppRoles.Veteriner);
                var vetUser4 = await EnsureUserAsync(userManager, "dr.burak@veterinerklinik.com", "sau", "Burak", "Şahin", "05550000007", AppRoles.Veteriner);
                var vetUser5 = await EnsureUserAsync(userManager, "dr.elif@veterinerklinik.com", "sau", "Elif", "Yıldız", "05550000008", AppRoles.Veteriner);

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

                var vet3 = new Veteriner
                {
                    UserId = vetUser3.Id,
                    UzmanlikAlani = "Dermatoloji ve Alerji Hastalıkları",
                    Biyografi = "Evcil hayvanlarda kronik deri hastalıkları, alerji tedavileri ve koruyucu aşı takibi üzerine çalışmaktadır.",
                    AktifMi = true
                };

                var vet4 = new Veteriner
                {
                    UserId = vetUser4.Id,
                    UzmanlikAlani = "Ortopedi ve Cerrahi",
                    Biyografi = "Ortopedik muayene, kısırlaştırma operasyonları ve cerrahi müdahalelerde deneyimli hekim.",
                    AktifMi = true
                };

                var vet5 = new Veteriner
                {
                    UserId = vetUser5.Id,
                    UzmanlikAlani = "Egzotik ve Kanatlı Hayvan Sağlığı",
                    Biyografi = "Kuş, tavşan, kemirgen ve küçük evcil dostların muayene ve ağız-diş bakım süreçlerinde uzman.",
                    AktifMi = true
                };

                context.Veterinerler.AddRange(vet1, vet2, vet3, vet4, vet5);
                await context.SaveChangesAsync();

                AddVeterinerHizmetleri(context, vet1.Id, hizmetler, ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı"]);
                AddVeterinerHizmetleri(context, vet2.Id, hizmetler, ["Genel Muayene", "Diş Taşı Temizliği", "Kısırlaştırma Operasyonu"]);
                AddVeterinerHizmetleri(context, vet3.Id, hizmetler, ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı"]);
                AddVeterinerHizmetleri(context, vet4.Id, hizmetler, ["Genel Muayene", "Kısırlaştırma Operasyonu"]);
                AddVeterinerHizmetleri(context, vet5.Id, hizmetler, ["Genel Muayene", "Diş Taşı Temizliği", "Karma Aşı"]);

                DayOfWeek[] haftaIci = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
                DayOfWeek[] altiGun = [.. haftaIci, DayOfWeek.Saturday];
                DayOfWeek[] selinGunler = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday];
                DayOfWeek[] burakGunler = [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday];

                AddMusaitlikler(context, vet1.Id, haftaIci, new TimeSpan(9, 0, 0), new TimeSpan(17, 0, 0));
                AddMusaitlikler(context, vet2.Id, altiGun, new TimeSpan(10, 0, 0), new TimeSpan(18, 0, 0));
                AddMusaitlikler(context, vet3.Id, selinGunler, new TimeSpan(9, 30, 0), new TimeSpan(17, 30, 0));
                AddMusaitlikler(context, vet4.Id, burakGunler, new TimeSpan(9, 0, 0), new TimeSpan(17, 0, 0));
                AddMusaitlikler(context, vet5.Id, haftaIci, new TimeSpan(10, 0, 0), new TimeSpan(18, 0, 0));

                await context.SaveChangesAsync();
            }

            // Örnek müşteriler (üyeler), evcil hayvanlar ve aşı kayıtları yalnızca ilk kurulumda oluşturulur.
            if (!await context.EvcilHayvanlar.AnyAsync())
            {
                var uye1 = await EnsureUserAsync(userManager, "uye@veterinerklinik.com", "sau", "Zeynep", "Kaya", "05550000004", AppRoles.Uye);
                var uye2 = await EnsureUserAsync(userManager, "uye2@veterinerklinik.com", "sau", "Mert", "Arslan", "05550000005", AppRoles.Uye);
                var uye3 = await EnsureUserAsync(userManager, "uye3@veterinerklinik.com", "sau", "Elif", "Koç", "05550000009", AppRoles.Uye);
                var uye4 = await EnsureUserAsync(userManager, "uye4@veterinerklinik.com", "sau", "Caner", "Aydın", "05550000010", AppRoles.Uye);
                var uye5 = await EnsureUserAsync(userManager, "uye5@veterinerklinik.com", "sau", "Deniz", "Çetin", "05550000011", AppRoles.Uye);

                var pet1 = new EvcilHayvan { SahipId = uye1.Id, Ad = "Pamuk", Tur = "Kedi", Irk = "Tekir", DogumTarihi = new DateTime(2023, 5, 10), Kilo = 4.2m };
                var pet2 = new EvcilHayvan { SahipId = uye1.Id, Ad = "Karabaş", Tur = "Köpek", Irk = "Golden Retriever", DogumTarihi = new DateTime(2022, 3, 18), Kilo = 28.5m };
                var pet3 = new EvcilHayvan { SahipId = uye2.Id, Ad = "Maviş", Tur = "Kuş", Irk = "Muhabbet Kuşu", DogumTarihi = new DateTime(2024, 8, 2), Kilo = 0.08m };
                var pet4 = new EvcilHayvan { SahipId = uye2.Id, Ad = "Tarçın", Tur = "Tavşan", Irk = "Hollanda Lop", DogumTarihi = new DateTime(2024, 1, 20), Kilo = 1.9m };
                var pet5 = new EvcilHayvan { SahipId = uye2.Id, Ad = "Duman", Tur = "Kedi", Irk = "British Shorthair", DogumTarihi = new DateTime(2021, 11, 5), Kilo = 5.4m };
                var pet6 = new EvcilHayvan { SahipId = uye3.Id, Ad = "Pati", Tur = "Köpek", Irk = "Beagle", DogumTarihi = new DateTime(2023, 2, 14), Kilo = 11.3m };
                var pet7 = new EvcilHayvan { SahipId = uye3.Id, Ad = "Boncuk", Tur = "Kedi", Irk = "Scottish Fold", DogumTarihi = new DateTime(2022, 9, 25), Kilo = 4.6m };
                var pet8 = new EvcilHayvan { SahipId = uye4.Id, Ad = "Zeytin", Tur = "Köpek", Irk = "Pug", DogumTarihi = new DateTime(2021, 6, 30), Kilo = 7.8m };
                var pet9 = new EvcilHayvan { SahipId = uye4.Id, Ad = "Limon", Tur = "Kuş", Irk = "Sultan Papağanı", DogumTarihi = new DateTime(2023, 12, 1), Kilo = 0.11m };
                var pet10 = new EvcilHayvan { SahipId = uye5.Id, Ad = "Şans", Tur = "Kedi", Irk = "Sarman", DogumTarihi = new DateTime(2024, 4, 12), Kilo = 3.5m };

                context.EvcilHayvanlar.AddRange(pet1, pet2, pet3, pet4, pet5, pet6, pet7, pet8, pet9, pet10);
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
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet6.Id,
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = DateTime.Today.AddMonths(-12),
                        SonrakiDozTarihi = DateTime.Today.AddDays(-5),
                        Aciklama = "Yıllık tekrar tarihi geldi."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet7.Id,
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-3),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(9),
                        Aciklama = "Aşı karnesine işlendi."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet8.Id,
                        AsiAdi = "Bronşin Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-11),
                        SonrakiDozTarihi = DateTime.Today.AddDays(20),
                        Aciklama = "Solunum yolu koruyucu doz."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pet10.Id,
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = DateTime.Today.AddMonths(-1),
                        SonrakiDozTarihi = DateTime.Today.AddDays(10),
                        Aciklama = "Yavru 2. rapel dozu yaklaşıyor."
                    }
                );
                await context.SaveChangesAsync();
            }

            // Örnek satın alınan/tamamlanan ve planlı randevular yalnızca ilk kurulumda oluşturulur.
            if (!await context.Randevular.AnyAsync())
            {
                var veterinerler = await context.Veterinerler.OrderBy(v => v.Id).ToListAsync();
                var hizmetMap = await context.Hizmetler.ToDictionaryAsync(h => h.Ad);
                var hayvanlar = await context.EvcilHayvanlar.OrderBy(e => e.Id).ToListAsync();

                if (veterinerler.Count > 0 && hayvanlar.Count > 0 && hizmetMap.TryGetValue("Genel Muayene", out var genelMuayene))
                {
                    var vet1 = veterinerler[0];
                    var vet2 = veterinerler.Count > 1 ? veterinerler[1] : vet1;
                    var vet3 = veterinerler.Count > 2 ? veterinerler[2] : vet1;
                    var vet4 = veterinerler.Count > 3 ? veterinerler[3] : vet2;
                    var vet5 = veterinerler.Count > 4 ? veterinerler[4] : vet1;

                    hizmetMap.TryGetValue("Karma Aşı", out var karmaAsi);
                    hizmetMap.TryGetValue("Kuduz Aşısı", out var kuduzAsi);
                    hizmetMap.TryGetValue("Diş Taşı Temizliği", out var disBakimi);
                    hizmetMap.TryGetValue("Kısırlaştırma Operasyonu", out var kisirlastirma);

                    var gelecekIsGunu = NextWeekday(DateTime.Today.AddDays(1));
                    var ikinciIsGunu = NextWeekday(gelecekIsGunu.AddDays(1));

                    var ornekRandevular = new List<Randevu>
                    {
                        CreateSampleRandevu(
                            hayvanlar[0].Id, vet1.Id, genelMuayene,
                            DateTime.Today.AddDays(-12).AddHours(10),
                            RandevuDurumu.Tamamlandi,
                            "Rutin yıllık kontrol.",
                            "Genel sağlık durumu iyi, kilo normal aralıkta. 6 ay sonra tekrar kontrol önerildi."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(4, hayvanlar.Count - 1)].Id, vet2.Id, kisirlastirma ?? genelMuayene,
                            DateTime.Today.AddDays(-10).AddHours(11),
                            RandevuDurumu.Tamamlandi,
                            "Planlı kısırlaştırma operasyonu.",
                            "Operasyon sorunsuz tamamlandı, dikiş kontrolü 7 gün sonra yapılacak."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(5, hayvanlar.Count - 1)].Id, vet3.Id, karmaAsi ?? genelMuayene,
                            DateTime.Today.AddDays(-8).AddHours(14),
                            RandevuDurumu.Tamamlandi,
                            "Yıllık karma aşı ve tüy kontrolü.",
                            "Muayene bulguları doğal, karma aşı uygulandı ve aşı kartına işlendi."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(7, hayvanlar.Count - 1)].Id, vet2.Id, disBakimi ?? genelMuayene,
                            DateTime.Today.AddDays(-5).AddHours(15),
                            RandevuDurumu.Tamamlandi,
                            "Ağız kokusu ve diş taşı şikayeti.",
                            "Ultrasonik diş taşı temizliği yapıldı, yumuşak mama ve ağız bakım solüsyonu önerildi."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(6, hayvanlar.Count - 1)].Id, vet4.Id, kisirlastirma ?? genelMuayene,
                            DateTime.Today.AddDays(-3).AddHours(10),
                            RandevuDurumu.Tamamlandi,
                            "Operasyon öncesi değerlendirme ve kısırlaştırma.",
                            "Anestezi ve cerrahi işlem komplikasyonsuz tamamlandı, antibiyotik reçete edildi."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(2, hayvanlar.Count - 1)].Id, vet5.Id, genelMuayene,
                            DateTime.Today.AddDays(-2).AddHours(13),
                            RandevuDurumu.Tamamlandi,
                            "Kanat tüyü dökülmesi ve vitamin kontrolü.",
                            "Mevsimsel tüy değişimi saptandı, multivitamin desteği başlandı."),

                        CreateSampleRandevu(
                            hayvanlar[0].Id, vet1.Id, karmaAsi ?? genelMuayene,
                            gelecekIsGunu.AddHours(10),
                            RandevuDurumu.Onaylandi,
                            "Takip aşı randevusu."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(7, hayvanlar.Count - 1)].Id, vet3.Id, kuduzAsi ?? genelMuayene,
                            ikinciIsGunu.AddHours(14),
                            RandevuDurumu.Onaylandi,
                            "Yıllık kuduz aşısı yenileme."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(1, hayvanlar.Count - 1)].Id, vet1.Id, genelMuayene,
                            gelecekIsGunu.AddHours(11),
                            RandevuDurumu.Bekliyor,
                            "İştahsızlık ve halsizlik şikayeti."),

                        CreateSampleRandevu(
                            hayvanlar[Math.Min(9, hayvanlar.Count - 1)].Id, vet5.Id, karmaAsi ?? genelMuayene,
                            ikinciIsGunu.AddHours(11),
                            RandevuDurumu.Bekliyor,
                            "Yavru kedi rapel aşı talebi.")
                    };

                    context.Randevular.AddRange(ornekRandevular);
                    await context.SaveChangesAsync();
                }
            }
        }

        private static DateTime NextWeekday(DateTime start)
        {
            var date = start.Date;
            while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                date = date.AddDays(1);
            }

            return date;
        }

        private static Randevu CreateSampleRandevu(
            int evcilHayvanId,
            int veterinerId,
            Hizmet hizmet,
            DateTime baslangic,
            RandevuDurumu durum,
            string? sikayetNotu = null,
            string? muayeneNotu = null) =>
            new()
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmet.Id,
                BaslangicTarihiSaati = baslangic,
                BitisTarihiSaati = baslangic.AddMinutes(hizmet.SureDakika),
                Ucret = hizmet.Ucret,
                Durum = durum,
                SikayetNotu = sikayetNotu,
                MuayeneNotu = muayeneNotu
            };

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
