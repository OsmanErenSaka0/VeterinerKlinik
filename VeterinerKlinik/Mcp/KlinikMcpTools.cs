using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp
{
    [McpServerToolType]
    public class KlinikMcpTools(
        IRandevuService randevuService,
        IAsiTakvimiService asiTakvimiService,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        private static readonly JsonSerializerOptions JsonAyar = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            // Türkçe karakterlerin (ş, ğ, ı vb.) \u015F gibi kaçış dizisine dönüşmeden okunaklı kalmasını sağlar.
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        // Yapay zekâ asistanının aktif hizmet, hekim ve kullanıcının erişebildiği hayvan ID'lerini keşfetmesini sağlar.
        [McpServerTool(Name = "klinik_katalog", ReadOnly = true)]
        [Description("SakaVet kliniğindeki aktif hizmetleri, veteriner hekimleri ve oturumdaki kullanıcının yetkili olduğu evcil hayvanları listeler.")]
        public async Task<CallToolResult> KlinikKatalogAsync(CancellationToken cancellationToken = default)
        {
            var (userId, isAdmin, isVeteriner) = GetCurrentUserContext();
            if (string.IsNullOrEmpty(userId))
            {
                return Hata(new { basarili = false, yetkisizMi = true, hata = "Kimlik doğrulaması gereklidir." });
            }

            var isStaff = isAdmin || isVeteriner;

            var hizmetler = await context.Hizmetler
                .AsNoTracking()
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ad)
                .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
                .ToListAsync(cancellationToken);

            var veterinerler = await context.Veterinerler
                .AsNoTracking()
                .Where(v => v.AktifMi)
                .OrderBy(v => v.User!.Ad)
                .Select(v => new
                {
                    v.Id,
                    AdSoyad = "Dr. " + v.User!.Ad + " " + v.User.Soyad,
                    v.UzmanlikAlani,
                    HizmetIdler = v.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList()
                })
                .ToListAsync(cancellationToken);

            var hayvanQuery = context.EvcilHayvanlar.AsNoTracking().AsQueryable();
            if (!isStaff)
            {
                hayvanQuery = hayvanQuery.Where(e => e.SahipId == userId);
            }

            var evcilHayvanlar = await hayvanQuery
                .OrderBy(e => e.Ad)
                .Select(e => new { e.Id, e.Ad, e.Tur, e.Irk })
                .ToListAsync(cancellationToken);

            return Basarili(new
            {
                basarili = true,
                hizmetler,
                veterinerler,
                evcilHayvanlar
            });
        }

        // Seçilen veteriner, hizmet ve tarih için çakışmasız uygun saat dilimlerini döndürür.
        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Belirtilen veteriner hekim, hizmet ve tarih (YYYY-AA-GG) için çakışmasız uygun randevu başlangıç saatlerini döndürür.")]
        public async Task<CallToolResult> UygunSaatlerAsync(
            [Description("Veteriner hekim kimliği (Id)")] int veterinerId,
            [Description("Hizmet kimliği (Id)")] int hizmetId,
            [Description("Sorgulanacak tarih (YYYY-MM-DD formatında, örn: 2026-12-16)")] string tarih,
            CancellationToken cancellationToken = default)
        {
            if (!DateTime.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return Hata(new
                {
                    basarili = false,
                    hata = "Tarih formatı geçersiz. Lütfen YYYY-MM-DD formatında giriniz (örn: 2026-12-16)."
                });
            }

            var saatler = await randevuService.GetUygunSaatlerAsync(veterinerId, hizmetId, secilenTarih, cancellationToken);

            return Basarili(new
            {
                basarili = true,
                veterinerId,
                hizmetId,
                tarih = secilenTarih.ToString("yyyy-MM-dd"),
                uygunSaatSayisi = saatler.Count,
                uygunSaatler = saatler.Select(s => s.ToString(@"hh\:mm")).ToList()
            });
        }

        // Yetki ve IDOR kurallarıyla evcil hayvan aşı geçmişi ve yaklaşan aşı takvimini sorgular.
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Evcil hayvanların geçmiş ve yaklaşan aşı kayıtlarını döndürür. Üyeler yalnızca kendi hayvanlarını sorgulayabilir.")]
        public async Task<CallToolResult> AsiTakvimiAsync(
            [Description("İsteğe bağlı evcil hayvan kimliği (Id); boş bırakılırsa yetkili tüm hayvanlar listelenir")] int? evcilHayvanId = null,
            [Description("Filtre türü: tumu, yaklasan, planli veya gecikmis")] string filtre = "tumu",
            CancellationToken cancellationToken = default)
        {
            var (userId, isAdmin, isVeteriner) = GetCurrentUserContext();
            if (string.IsNullOrEmpty(userId))
            {
                return Hata(new { basarili = false, yetkisizMi = true, hata = "Kimlik doğrulaması gereklidir." });
            }

            var sonuc = await asiTakvimiService.GetAsiTakvimiAsync(
                userId,
                isStaff: isAdmin || isVeteriner,
                evcilHayvanId,
                filtre,
                cancellationToken);

            if (!sonuc.Basarili)
            {
                return Hata(new
                {
                    basarili = false,
                    yetkisizMi = sonuc.YetkisizMi,
                    hata = sonuc.HataMesaji ?? "Aşı takvimi alınamadı."
                });
            }

            var kayitlar = sonuc.Kayitlar.Select(a => new
            {
                a.Id,
                a.EvcilHayvanId,
                EvcilHayvanAdi = a.EvcilHayvan?.Ad ?? string.Empty,
                EvcilHayvanTuru = a.EvcilHayvan?.Tur ?? string.Empty,
                a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                Durum = AsiTakvimHelper.DurumEtiketi(a.SonrakiDozTarihi),
                a.Aciklama
            }).ToList();

            return Basarili(new
            {
                basarili = true,
                kayitSayisi = kayitlar.Count,
                kayitlar
            });
        }

        // Hizmet süresi, çalışma saati, çakışma ve sahiplik (IDOR) kontrolleriyle yeni randevu oluşturur.
        [McpServerTool(Name = "randevu_olustur", ReadOnly = false)]
        [Description("Belirtilen evcil hayvan, veteriner hekim, hizmet ve tarih-saat için çakışma ve yetki kontrolü yaparak yeni randevu oluşturur.")]
        public async Task<CallToolResult> RandevuOlusturAsync(
            [Description("Evcil hayvan kimliği (Id)")] int evcilHayvanId,
            [Description("Veteriner hekim kimliği (Id)")] int veterinerId,
            [Description("Hizmet kimliği (Id)")] int hizmetId,
            [Description("Randevu başlangıç tarih ve saati (YYYY-MM-DD HH:mm veya YYYY-MM-DDTHH:mm formatında)")] string tarihSaat,
            [Description("İsteğe bağlı şikayet veya ön not")] string? sikayetNotu = null,
            CancellationToken cancellationToken = default)
        {
            var (userId, isAdmin, isVeteriner) = GetCurrentUserContext();
            if (string.IsNullOrEmpty(userId))
            {
                return Hata(new { basarili = false, yetkisizMi = true, hata = "Kimlik doğrulaması gereklidir." });
            }

            if (isVeteriner && !isAdmin)
            {
                return Hata(new
                {
                    basarili = false,
                    yetkisizMi = true,
                    hata = "Veteriner rolüyle müşteri randevusu oluşturulamaz."
                });
            }

            string[] kabulEdilenFormatlar = ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss"];
            if (!DateTime.TryParseExact(
                    tarihSaat?.Trim(),
                    kabulEdilenFormatlar,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var baslangic))
            {
                return Hata(new
                {
                    basarili = false,
                    hata = "Tarih-saat formatı geçersiz. Lütfen 'YYYY-MM-DD HH:mm' formatında giriniz (örn: 2026-12-16 10:30)."
                });
            }

            var sonuc = await randevuService.RandevuOlusturAsync(new RandevuOlusturIstek
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicTarihiSaati = baslangic,
                SikayetNotu = sikayetNotu
            }, userId, isAdmin, cancellationToken);

            if (!sonuc.Basarili || sonuc.Randevu == null)
            {
                return Hata(new
                {
                    basarili = false,
                    yetkisizMi = sonuc.YetkisizMi,
                    hata = sonuc.HataMesaji ?? "Randevu oluşturulamadı."
                });
            }

            return Basarili(new
            {
                basarili = true,
                mesaj = "Randevu talebi başarıyla oluşturuldu.",
                randevuId = sonuc.Randevu.Id,
                baslangic = sonuc.Randevu.BaslangicTarihiSaati.ToString("yyyy-MM-dd HH:mm"),
                bitis = sonuc.Randevu.BitisTarihiSaati.ToString("yyyy-MM-dd HH:mm"),
                ucret = sonuc.Randevu.Ucret,
                durum = RandevuDurumHelper.TurkceAd(sonuc.Randevu.Durum)
            });
        }

        private (string UserId, bool IsAdmin, bool IsVeteriner) GetCurrentUserContext()
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return (string.Empty, false, false);
            }

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = user.IsInRole(AppRoles.Admin);
            var isVeteriner = user.IsInRole(AppRoles.Veteriner);
            return (userId, isAdmin, isVeteriner);
        }

        // Başarılı araç sonucunu MCP standardındaki metin içerik bloğu olarak döndürür.
        private static CallToolResult Basarili(object value) => SonucOlustur(value, hataMi: false);

        // Yetki/doğrulama hatalarını MCP standardına uygun şekilde isError = true ile döndürür.
        private static CallToolResult Hata(object value) => SonucOlustur(value, hataMi: true);

        private static CallToolResult SonucOlustur(object value, bool hataMi) => new()
        {
            Content = [new TextContentBlock { Text = JsonSerializer.Serialize(value, JsonAyar) }],
            IsError = hataMi
        };
    }
}
