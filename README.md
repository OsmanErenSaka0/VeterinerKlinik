# SakaVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** B241200025
* **Adı Soyadı:** Osman Eren Saka
* **Ders / Dönem:** Web Programlama — 2026-2027 Güz Dönemi
* **Ders Grubu:** A
* **Çalışma Şekli:** Bireysel Proje
* **GitHub Deposu:** https://github.com/OsmanErenSaka0/VeterinerKlinik

---

## 1. Proje Hakkında

**SakaVet**, bir veteriner kliniğinin hizmet kataloğunu, veteriner hekimlerinin uzmanlık ve çalışma saatlerini, üyelere ait evcil hayvanların sağlık/aşı geçmişini ve çakışmasız randevu süreçlerini tek çatı altında yönetmek amacıyla **ASP.NET Core MVC (.NET 10 LTS)** ile geliştirilmiş kapsamlı bir web uygulamasıdır.

Uygulama; geleneksel MVC arayüzüne ek olarak dinamik raporlama ve harici istemciler için **REST API** uçları ile yapay zekâ asistanlarının sistem verilerini güvenli biçimde sorgulayıp işlem yapabilmesi için **`ModelContextProtocol.AspNetCore`** tabanlı yetki korumalı bir **MCP (Model Context Protocol)** sunucusu barındırmaktadır.

### Öne Çıkan Özellikler
* **Rol Bazlı Özelleştirilmiş Ana Sayfalar:**
  * **Yönetici (`Admin`):** Toplam tamamlanan ciro, aylık ciro, planlı/bekleyen ciro, hizmet bazlı ciro dağılımı ve öncelikli randevular panosu.
  * **Veteriner (`Veteriner`):** Bugün vurgulu haftalık çalışma takvimi, bugünkü/bekleyen randevu sayaçları ve kendi hasta randevuları listesi.
  * **Üye (`Uye`):** Sahip olduğu evcil hayvan kartları, yaklaşan ve geçmiş randevularına hızlı erişim.
  * **Ziyaretçi:** Klinik çalışma bilgileri, uzman hekim sayısı ve öne çıkan hizmetler vitrini.
* **Çakışmasız Randevu Motoru:** Seçilen hizmetin süresine (`SureDakika`), veterinerin ilgili gündeki çalışma saatlerine ve onaylı/bekleyen mevcut randevularına göre 15 dakikalık aralıklarla çakışmasız uygun saat üretimi.
* **Muayene ve Aşı Takvimi Yönetimi:** Veteriner hekimlerin tamamlanan randevulara muayene notu girmesi, evcil hayvanların geçmiş/yaklaşan/gecikmiş aşı kayıtlarının takibi.
* **Güvenli Fotoğraf Yükleme ve Veri Bütünlüğü:** Evcil hayvan fotoğrafları için format/boyut doğrulaması (5 MB), kırpılmadan görüntüleme ve geçmiş randevusu olan hekimlerin silinmeden pasife alınıp tekrar aktifleştirilebilmesi.
* **Modern, Erişilebilir Arayüz:** Göz yormayan okaliptüs yeşili tema, anlık **Aydınlık / Karanlık Mod** geçişi (`localStorage`), tema duyarlı şeffaf logolar, fare üzerine gelince açılan sadeleştirilmiş üst menü ve Türkçe hesap yönetimi ekranları.
* **REST API ve Yerleşik Canlı MCP Test Paneli:** Harici istemciler veya `/McpBilgi` ekranı üzerinden doğrudan JSON-RPC 2.0 istekleri ve `401`/IDOR güvenlik testleri çalıştırabilme.

---

## 2. Sistem Mimarisi ve Kullanılan Teknolojiler

Uygulama, iş kurallarının tek merkezde tutulduğu katmanlı bir mimari izler. MVC denetleyicileri, REST API uçları ve MCP araçları aynı **Ortak Servis Katmanı**nı (`IRandevuService`, `IAsiTakvimiService`) kullanarak randevu çakışması, rol ve sahiplik (IDOR) kurallarını tutarlı biçimde uygular.

```mermaid
flowchart TD
    Browser["Web Tarayıcı (Bootstrap 5 + Fetch API)"] --> MVC["ASP.NET Core MVC Controllers & Razor Pages"]
    Browser --> API["REST API (/api/hekimler, /api/randevular, /api/asilar, /api/raporlar)"]
    AI["Yapay Zekâ / MCP İstemcisi veya Canlı Test Paneli"] -->|"Authorization: Bearer"| MCP["MCP Sunucusu (/mcp · Streamable HTTP)"]

    MVC --> Services["Ortak Servis Katmanı (IRandevuService, IAsiTakvimiService)"]
    API --> Services
    MCP --> Services

    MVC --> DbContext["ApplicationDbContext (EF Core Code-First)"]
    API --> DbContext
    MCP --> DbContext
    Services --> DbContext

    DbContext --> SQL[("SQL Server / LocalDB")]
```

### Teknoloji Yığını
| Katman | Teknoloji / Paket | Sürüm |
|---|---|---|
| Çerçeve | ASP.NET Core MVC & Razor Pages (.NET LTS) | `.NET 10.0` |
| Veri Erişimi | Entity Framework Core (Code-First, Migrations, LINQ) & SQL Server | `10.0.16` |
| Kimlik & Yetki | ASP.NET Core Identity (Rol + Cookie + DataProtection Bearer) | `10.0.16` |
| MCP Sunucusu | `ModelContextProtocol.AspNetCore` (Resmi C# SDK) | `2.4.1` |
| Ön Yüz | Bootstrap 5, HTML5, CSS3 (Light/Dark Değişkenleri), Vanilla JS, jQuery Validation | Bootstrap 5.3 |

---

## 3. Veritabanı Tasarımı (ER Diyagramı)

Veritabanı **Entity Framework Core Code-First** yaklaşımıyla tasarlanmış ve SQL Server üzerinde migration'larla oluşturulmuştur. Veri bütünlüğü için randevu ilişkilerinde `DeleteBehavior.Restrict`, veteriner-hizmet eşleşmesinde bileşik birincil anahtar (`VeterinerId`, `HizmetId`), veteriner-kullanıcı eşleşmesinde ise benzersiz indeks (`UserId`) tanımlanmıştır.

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string UserName
        string Email
        string PhoneNumber
        string Ad
        string Soyad
    }

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool AktifMi
    }

    Veteriner {
        int Id PK
        string UserId FK "Unique"
        string UzmanlikAlani
        string Biyografi
        bool AktifMi
    }

    VeterinerHizmet {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun "DayOfWeek"
        time BaslangicSaati
        time BitisSaati
        bool MusaitMi
    }

    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        string Aciklama
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicTarihiSaati
        datetime BitisTarihiSaati
        decimal Ucret
        int Durum "Enum: 0..3"
        string SikayetNotu
        string MuayeneNotu
        datetime OlusturulmaTarihi
    }

    ApplicationUser ||--o| Veteriner : "hekim profili (1:0..1)"
    ApplicationUser ||--o{ EvcilHayvan : "sahip olur (1:N)"
    Veteriner ||--o{ VeterinerHizmet : "verebilir (1:N)"
    Hizmet ||--o{ VeterinerHizmet : "atanır (1:N)"
    Veteriner ||--o{ VeterinerMusaitlik : "çalışma saatleri (1:N)"
    EvcilHayvan ||--o{ AsiKaydi : "aşı geçmişi (1:N)"
    EvcilHayvan ||--o{ Randevu : "randevuları (1:N)"
    Veteriner ||--o{ Randevu : "muayeneleri (1:N)"
    Hizmet ||--o{ Randevu : "hizmet türü (1:N)"
```

---

## 4. Rol, Yetki ve Güvenlik Tasarımı

### Rol Yetki Matrisi
| Modül / İşlem | Ziyaretçi | Üye (`Uye`) | Veteriner (`Veteriner`) | Yönetici (`Admin`) |
|---|:---:|:---:|:---:|:---:|
| Klinik Bilgileri, Hizmetler ve Aktif Hekimleri Görüntüleme | ✅ | ✅ | ✅ | ✅ |
| Klinik, Hizmet ve Hekim Ekleme / Düzenleme / Pasife Alma | ❌ | ❌ | ❌ | ✅ |
| Çalışma ve Müsaitlik Saatlerini Düzenleme | ❌ | ❌ | ✅ *(Yalnızca kendi)* | ✅ *(Tüm hekimler)* |
| Evcil Hayvan Ekleme / Düzenleme / Silme | ❌ | ✅ *(Yalnızca kendi)* | ❌ *(Görüntüleme)* | ✅ *(Tümü)* |
| Üyeler ve Hayvanlarını Gruplu Görüntüleme | ❌ | ❌ | ✅ | ✅ |
| Randevu Oluşturma | ❌ | ✅ *(Kendi hayvanı)* | ❌ | ✅ |
| Randevu Onaylama / Reddetme / Tamamlama / Muayene Notu | ❌ | ❌ | ✅ *(Kendi randevuları)* | ✅ *(Tümü)* |
| Aşı Takvimi Görüntüleme | ❌ | ✅ *(Kendi hayvanları)* | ✅ *(Tümü)* | ✅ *(Tümü)* |
| Aşı Kaydı Ekleme / Düzenleme / Silme | ❌ | ❌ | ✅ | ✅ |
| Dinamik Raporlar (`/Raporlar` & `/api/raporlar/ozet`) | ❌ | ❌ | ✅ *(Yalnızca kendi)* | ✅ *(Tüm klinik)* |
| MCP Sunucusu (`/mcp`) & Canlı Test Paneli (`/McpBilgi`) | ❌ | ✅ *(Sahiplik sınırıyla)* | ✅ *(Yetki sınırıyla)* | ✅ |

### Uygulanan Güvenlik Önlemleri
* **IDOR (Doğrudan Nesne Referansı) Koruması:** Üyeler URL, REST API veya MCP parametrelerinden başka bir üyenin `evcilHayvanId` veya `randevuId` değerini gönderdiğinde istek sunucu tarafında engellenir (`403 Forbidden` veya MCP'de `isError: true`).
* **Parola ve Gizli Bilgi Güvenliği:** Parolalar ASP.NET Core Identity ile tek yönlü özetlenerek (hashing) saklanır. Veritabanı bağlantı cümlesi `appsettings.json` içinde tutulmaz; geliştirme ortamında **User Secrets** ile yönetilir.
* **API ve MCP Yetkilendirmesi:** `/api` uçlarına yetkisiz erişimde HTML yönlendirmesi yerine `401 Unauthorized` / `403 Forbidden` döndürülür. `/mcp` ucu yalnızca `IDataProtectionProvider` ile kriptografik imzalanmış kişisel **Bearer Token** (`McpBearer`) kabul eder; eksik veya geçersiz anahtarda `401 Unauthorized` ve `WWW-Authenticate: Bearer` başlığı döner.
* **CSRF, Dosya ve Sayı Doğrulaması:** Tüm veri değiştiren formlar `[ValidateAntiForgeryToken]` ile korunur; fotoğraf yüklemelerinde uzantı, MIME türü ve 5 MB boyut kontrolü yapılır; Türkçe/HTML5 ondalık sayı uyumu için özel `FlexibleDecimalModelBinder` kullanılır.

---

## 5. Kurulum ve Çalıştırma

### Gereksinimler
* **.NET 10.0 SDK**
* **SQL Server** veya **SQL Server Express LocalDB**
* Visual Studio 2022/2026 veya .NET CLI

### Adım Adım Kurulum

1. **Depoyu klonlayın ve web projesi dizinine geçin:**
   ```bash
   git clone https://github.com/OsmanErenSaka0/VeterinerKlinik.git
   cd VeterinerKlinik/VeterinerKlinik
   ```

2. **Veritabanı bağlantı dizesini User Secrets olarak tanımlayın:**
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=VeterinerKlinikDb;Trusted_Connection=True;MultipleActiveResultSets=true"
   ```

3. **Veritabanı tablolarını oluşturun ve uygulamayı çalıştırın:**
   ```bash
   dotnet ef database update
   dotnet run
   ```
   > Uygulama ilk kez boş bir veritabanında başlatıldığında `SeedData.InitializeAsync` otomatik olarak rolleri, yönetici hesabını ve örnek başlangıç verilerini (klinik, 5 hizmet, 5 veteriner, 5 üye, 10 evcil hayvan, 7 aşı kaydı ve 10 randevu) oluşturur. Sonraki açılışlarda kullanıcıların yaptığı değişikliklere dokunmaz.

### Başlangıç Test Hesapları (İlk Kurulum Seed Data)
| Rol | E-posta | Şifre |
|---|---|---|
| **Admin** | `b241200025@sakarya.edu.tr` | `sau` |
| **Veteriner** | `dr.ayse@veterinerklinik.com` / `dr.mehmet@veterinerklinik.com` | `sau` |
| **Üye** | `uye@veterinerklinik.com` / `uye2@veterinerklinik.com` | `sau` |

---

## 6. REST API Dokümantasyonu ve Örnek Çıktılar

### Uç Nokta Listesi
| Metod | Uç Nokta | Yetki | Açıklama |
|---|---|---|---|
| `GET` | `/api/hekimler/musaitlik` | Herkese açık | Aktif hekimleri `uzmanlik`, `hizmetId` ve `gun` parametreleriyle filtreler. |
| `GET` | `/api/randevular/uygun-saatler` | Herkese açık | `veterinerId`, `hizmetId` ve `tarih` için çakışmasız saatleri döndürür. |
| `GET` | `/api/randevular` | Oturum gerekli | Kullanıcının yetkili olduğu randevuları `durum`, `baslangic`, `bitis` filtreleriyle listeler. |
| `GET` | `/api/randevular/{id}` | Oturum gerekli | IDOR kontrolüyle tekil randevu detayını döndürür. |
| `POST` | `/api/randevular` | `Uye`, `Admin` | Çakışma ve sahiplik kontrolü yaparak yeni randevu oluşturur (`201 Created`). |
| `GET` | `/api/asilar` | Oturum gerekli | IDOR kontrolüyle aşı takvimini (`evcilHayvanId`, `filtre`) döndürür. |
| `GET` | `/api/raporlar/ozet` | `Admin`, `Veteriner` | Tarih, hekim ve hizmet bazlı randevu/ciro kırılımını döndürür. |

### Örnek 1 — Uygun Randevu Saatlerini Sorgulama
**İstek:**
```http
GET /api/randevular/uygun-saatler?veterinerId=1&hizmetId=1&tarih=2026-12-17
```

**Yanıt (`200 OK`):**
```json
{
  "veterinerId": 1,
  "hizmetId": 1,
  "tarih": "2026-12-17",
  "uygunSaatler": [
    "09:00", "09:15", "09:30", "09:45", "10:00", "10:15",
    "10:30", "10:45", "11:00", "11:15", "11:30", "11:45",
    "12:00", "12:15", "12:30", "12:45", "13:00", "13:15",
    "13:30", "13:45", "14:00", "14:15", "14:30", "14:45",
    "15:00", "15:15", "15:30", "15:45", "16:00", "16:15", "16:30"
  ]
}
```

### Örnek 2 — Hekim ve Müsaitlik Filtreleme
**İstek:**
```http
GET /api/hekimler/musaitlik?hizmetId=1&gun=Monday
```

**Yanıt (`200 OK` — kısaltılmış):**
```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Kardelen Çelik",
    "uzmanlikAlani": "Dahiliye ve Koruyucu Hekimlik",
    "hizmetler": [
      { "id": 1, "ad": "Genel Muayene", "sureDakika": 30, "ucret": 500.00 },
      { "id": 2, "ad": "Karma Aşı", "sureDakika": 20, "ucret": 650.00 },
      { "id": 3, "ad": "Kuduz Aşısı", "sureDakika": 15, "ucret": 450.00 }
    ],
    "calismaGunleri": [
      { "gun": "Monday", "gunAdi": "Pazartesi", "baslangicSaati": "09:00", "bitisSaati": "17:00" }
    ]
  }
]
```

### Örnek 3 — Klinik Randevu ve Ciro Özeti (Admin)
**İstek:**
```http
GET /api/raporlar/ozet
```

**Yanıt (`200 OK` — özet):**
```json
{
  "baslangicTarihi": null,
  "bitisTarihi": null,
  "toplamRandevu": 14,
  "bekleyenSayisi": 4,
  "onaylananSayisi": 3,
  "reddedilenSayisi": 0,
  "tamamlananSayisi": 7,
  "gerceklesenCiro": 10500.00,
  "beklenenOnayliCiro": 4450.00,
  "hekimKirilimi": [
    {
      "veterinerId": 2,
      "veterinerAdSoyad": "Dr. Mehmet Demir",
      "uzmanlikAlani": "Cerrahi ve Ağız Sağlığı",
      "toplamRandevu": 3,
      "tamamlananRandevu": 2,
      "gerceklesenCiro": 4700.00
    }
  ],
  "hizmetKirilimi": [
    {
      "hizmetId": 5,
      "hizmetAdi": "Kısırlaştırma Operasyonu",
      "talepSayisi": 3,
      "tamamlananSayisi": 2,
      "gerceklesenCiro": 7000.00
    },
    {
      "hizmetId": 2,
      "hizmetAdi": "Karma Aşı",
      "talepSayisi": 3,
      "tamamlananSayisi": 2,
      "gerceklesenCiro": 1300.00
    }
  ]
}
```

### Örnek 4 — Üye Aşı Takvimi Sorgusu
**İstek (`uye@veterinerklinik.com` oturumuyla):**
```http
GET /api/asilar
```

**Yanıt (`200 OK`):**
```json
[
  {
    "id": 1,
    "evcilHayvanId": 1,
    "evcilHayvanAdi": "Pamuk",
    "evcilHayvanTuru": "Kedi",
    "sahipAdSoyad": "Zeynep Kaya",
    "asiAdi": "Karma Aşı",
    "yapildigiTarih": "2026-06-07",
    "sonrakiDozTarihi": "2027-06-07",
    "durumEtiketi": "Planlı",
    "aciklama": "İlk yıllık karma aşı tamamlandı."
  },
  {
    "id": 2,
    "evcilHayvanId": 2,
    "evcilHayvanAdi": "hamur",
    "evcilHayvanTuru": "Köpek",
    "sahipAdSoyad": "Zeynep Kaya",
    "asiAdi": "Kuduz Aşısı",
    "yapildigiTarih": "2026-01-07",
    "sonrakiDozTarihi": "2026-12-22",
    "durumEtiketi": "Yaklaşıyor (6 gün kaldı)",
    "aciklama": "Yaklaşan yıllık tekrar dozu."
  }
]
```

---

## 7. MCP (Model Context Protocol) Sunucusu ve Test Çıktıları

Uygulama içinde `ModelContextProtocol.AspNetCore` (`2.4.1`) ile `/mcp` adresinde **Stateless Streamable HTTP** tabanlı bir MCP sunucusu çalışmaktadır. İstemciler `/McpBilgi` sayfasından aldıkları kişisel **Bearer Token** ile (veya doğrudan sayfa içindeki **Canlı MCP JSON-RPC Test Paneli**nden) araçları çağırabilir.

### Kayıtlı MCP Araçları (`KlinikMcpTools`)
| Araç Adı | Tür | Parametreler | Açıklama |
|---|---|---|---|
| `klinik_katalog` | Salt okunur | *(Yok)* | Aktif hizmetleri, hekimleri ve oturumdaki kullanıcının yetkili olduğu evcil hayvanları döndürür. |
| `uygun_saatler` | Salt okunur | `veterinerId`, `hizmetId`, `tarih` (`YYYY-MM-DD`) | Ortak `IRandevuService` ile çakışmasız uygun saat dilimlerini döndürür. |
| `asi_takvimi` | Salt okunur | `evcilHayvanId?`, `filtre` (`tumu`/`yaklasan`/`planli`/`gecikmis`) | Ortak `IAsiTakvimiService` ile IDOR korumalı aşı takvimini döndürür. |
| `randevu_olustur` | Yazma | `evcilHayvanId`, `veterinerId`, `hizmetId`, `tarihSaat`, `sikayetNotu?` | Çakışma, çalışma saati ve sahiplik doğrulaması yaparak yeni randevu talebi oluşturur. |

### Test 1 — Yetkisiz İstek (`401 Unauthorized` Doğrulaması)
**İstek (`Authorization` başlığı olmadan):**
```http
POST /mcp
Content-Type: application/json
Accept: application/json, text/event-stream

{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}
```

**Yanıt:**
```http
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Bearer realm="SakaVet MCP"
```

### Test 2 — Yetkili Araç Çağrısı (`asi_takvimi`)
**İstek (`uye@veterinerklinik.com` Bearer anahtarıyla):**
```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": {
      "evcilHayvanId": 1,
      "filtre": "tumu"
    }
  }
}
```

**Sunucu Yanıtı (`200 OK`, `Content-Type: text/event-stream` — çözümlenmiş araç çıktısı, `isError: false`):**
```json
{
  "basarili": true,
  "kayitSayisi": 1,
  "kayitlar": [
    {
      "id": 1,
      "evcilHayvanId": 1,
      "evcilHayvanAdi": "Pamuk",
      "evcilHayvanTuru": "Kedi",
      "asiAdi": "Karma Aşı",
      "yapildigiTarih": "2026-06-07",
      "sonrakiDozTarihi": "2027-06-07",
      "durum": "Planlı",
      "aciklama": "İlk yıllık karma aşı tamamlandı."
    }
  ]
}
```

### Test 3 — IDOR Güvenlik Testi (Başka Üyenin Hayvanına Erişim Reddi)
**İstek (`uye2@veterinerklinik.com` Bearer anahtarıyla `uye1`'e ait `evcilHayvanId: 1` sorgusu):**
```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": {
      "evcilHayvanId": 1,
      "filtre": "tumu"
    }
  }
}
```

**Sunucu Yanıtı (`200 OK`, `isError: true`):**
```json
{
  "basarili": false,
  "yetkisizMi": true,
  "hata": "Yalnızca kendi evcil hayvanınızın aşı takvimini görüntüleyebilirsiniz."
}
```

---

## 8. Proje Klasör Yapısı

```text
VeterinerKlinik/
├── README.md
└── VeterinerKlinik/
    ├── Areas/Identity/Pages/Account/      # Türkçe Giriş, Kayıt, Çıkış, Erişim Reddi ve Hesap Yönetimi
    ├── Controllers/
    │   ├── Api/                           # Hekimler, Randevular, Aşılar ve Raporlar REST API denetleyicileri
    │   ├── HomeController.cs              # Rol bazlı ana sayfa (Admin/Veteriner/Üye/Ziyaretçi) ve Gizlilik
    │   ├── KlinikController.cs            # Klinik bilgileri yönetimi
    │   ├── HizmetlerController.cs         # Hizmet kataloğu CRUD
    │   ├── VeterinerlerController.cs      # Hekim yönetimi, müsaitlik ve pasife alma/aktifleştirme
    │   ├── EvcilHayvanlarController.cs    # Evcil hayvan CRUD ve güvenli fotoğraf yükleme
    │   ├── UyelerController.cs            # Üyeler ve hayvanları gruplu görünümü
    │   ├── RandevularController.cs        # Çakışmasız randevu akışı ve muayene notları
    │   ├── AsiTakvimiController.cs        # Aşı kayıtları ve takip filtreleri
    │   ├── RaporlarController.cs          # REST API destekli dinamik rapor ekranı
    │   └── McpBilgiController.cs          # Kişisel Bearer anahtar ve canlı MCP test paneli
    ├── Data/                              # ApplicationDbContext, Migrations ve SeedData
    ├── Mcp/                               # KlinikMcpTools, McpTokenService, McpBearerAuthenticationHandler
    ├── Models/                            # Varlık sınıfları, ViewModel'ler, DTO'lar ve FlexibleDecimalModelBinder
    ├── Services/                          # Ortak iş mantığı (RandevuService, AsiTakvimiService)
    ├── Views/                             # Razor görünümleri ve ortak _Layout / _LoginPartial
    └── wwwroot/                           # Yeşil tema & animasyonlu site.css, site.js ve tema logoları
```

---

## 9. Uygulama Ekran Görüntüleri

### 9.1. Yönetici (Admin) Ana Sayfası — Aydınlık Tema & Ciro Özeti
![Admin Ana Sayfa Aydınlık Tema](docs/screenshots/01-admin-anasayfa-aydinlik.jpg)

### 9.2. Üye Ana Sayfası — Karanlık Tema, Evcil Hayvanlarım ve Randevularım
![Üye Ana Sayfa Karanlık Tema](docs/screenshots/02-uye-anasayfa-karanlik.jpg)

### 9.3. Veteriner Hekim Ana Sayfası — Haftalık Çalışma Takvimi ve Randevular
![Veteriner Ana Sayfa](docs/screenshots/03-veteriner-anasayfa.jpg)

### 9.4. Çakışmasız Randevu Oluşturma Ekranı (`/Randevular/Create`)
![Yeni Randevu Al](docs/screenshots/04-randevu-olustur.jpg)

### 9.5. Evcil Hayvan Aşı Takvimi (`/AsiTakvimi`)
![Aşı Takvimi](docs/screenshots/05-asi-takvimi.jpg)

### 9.6. REST API Destekli Dinamik Randevu ve Ciro Raporları (`/Raporlar`)
![Randevu ve Ciro Raporları](docs/screenshots/06-raporlar-rest-api.jpg)

### 9.7. Canlı MCP Test Paneli — Yetkili JSON-RPC 2.0 Çağrısı (`HTTP 200`, `isError: false`)
![MCP Canlı Test HTTP 200](docs/screenshots/07-mcp-canli-test-200.jpg)

### 9.8. Canlı MCP Test Paneli — Anahtarsız Yetki Doğrulama Testi (`HTTP 401 Unauthorized`)
![MCP Yetkisiz 401 Testi](docs/screenshots/08-mcp-yetkisiz-401.jpg)
