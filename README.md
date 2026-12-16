# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası / Adı Soyadı:** b241200055 - Burak Özgen
* **Ders Grubu:** A Grubu
* **GitHub Bağlantısı:** https://github.com/burakozgen2/veteriner-klinik-sistemi

---

## 1. Proje Tanıtımı ve Kullanılan Teknolojiler

**Veteriner Kliniği Randevu ve Hasta Takip Sistemi**, evcil hayvan sahiplerinin (Üye), veteriner hekimlerin (Veteriner) ve klinik yöneticilerinin (Admin) tek bir çatı altında randevu, hasta ve aşı takibi süreçlerini yönetebildiği rol tabanlı bir web uygulamasıdır.

### Sistem Rolleri ve Temel Özellikler
- **Admin:** Klinik bilgilerini ve hizmetlerini (CRUD) yönetir, veteriner hekim hesabı oluşturur, uzmanlık ve hizmet eşleştirmelerini yapar, müsaitlik saatlerini düzenler, tüm randevuları yönetir ve REST API destekli ciro raporlarını görüntüler.
- **Veteriner:** Kendine ait haftalık müsaitlik saatlerini yönetir, kendisine gelen randevu taleplerini onaylar/reddeder, tamamlanan randevulara muayene notu ekler ve hastaların aşı kayıtlarını görüntüler/günceller.
- **Üye (Hayvan Sahibi):** Evcil hayvanlarını (fotoğraf yükleme destekli) ve aşı kayıtlarını yönetir, hizmet/veteriner/tarih seçimine göre dinamik boş saat dilimlerinden randevu alır, mevcut randevularını ve muayene notlarını takip eder.

### Kullanılan Teknolojiler
- **Platform & Çatı:** .NET 10 LTS, ASP.NET Core MVC
- **Veri Erişimi:** Entity Framework Core 10 (Code First), LINQ, SQL Server / LocalDB
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol bazlı yetkilendirme, IDOR koruması, özel `McpApiKeyAuthenticationHandler`)
- **Ön Yüz:** Razor Views, Bootstrap 5, jQuery Unobtrusive Validation, Fetch API
- **API & Yapay Zekâ Entegrasyonu:** ASP.NET Core REST API (DTO tabanlı), `ModelContextProtocol.AspNetCore` (MCP Sunucusu)

### Kurulum ve Çalıştırma Adımları

1. **Gizli Bağlantı Dizesi (Opsiyonel - Uzak/Şifreli SQL Server için):**
   `appsettings.json` dosyası yalnızca şifresiz LocalDB şablonu içerir. Şifreli bir bağlantı dizesi kullanmak için:
   ```powershell
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=SUNUCU;Database=VeterinerKlinikDb;User Id=KULLANICI;Password=SIFRE;TrustServerCertificate=True;"
   ```
2. **Veritabanı Migration'larını Uygulama:**
   ```powershell
   dotnet ef database update
   ```
3. **Uygulamayı Başlatma:**
   ```powershell
   dotnet run
   ```
   *(Uygulama ayağa kalktığında `DbInitializer` otomatik olarak rolleri, örnek kliniği, 3 temel hizmeti ve test kullanıcılarını oluşturur.)*

#### Varsayılan Test Hesapları
| Rol | E-posta | Şifre | MCP API Key |
| :--- | :--- | :--- | :--- |
| **Admin** | `b241200055@sakarya.edu.tr` | `sau` | `vet-admin-key-2026` |
| **Veteriner** | `veteriner@sakarya.edu.tr` | `sau` | `vet-doktor-key-2026` |
| **Üye** | `uye@sakarya.edu.tr` | `sau` | `vet-uye-key-2026` |

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Telefon
        string McpApiKey
        datetime KayitTarihi
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        timespan AcilisSaati
        timespan KapanisSaati
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string ApplicationUserId FK
        int KlinikId FK
        string AdSoyad
        string UzmanlikAlani
    }
    VeterinerHizmetler {
        int HizmetId FK
        int VeterinerId FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        timespan BaslangicSaati
        timespan BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        double Kilo
        string FotografUrl
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Notlar
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        decimal Ucret
        int Durum
        string MuayeneNotu
    }

    ApplicationUser ||--o| Veteriner : "veteriner profili"
    ApplicationUser ||--o{ EvcilHayvan : "sahip oldugu"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    Veteriner ||--o{ VeterinerHizmetler : "verebilir"
    Hizmet ||--o{ VeterinerHizmetler : "atanir"
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu alir"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "kapsar"
```

### Temel İş Kuralları
- **Çoka-Çok İlişki:** `Veteriner` ve `Hizmet` arasında `VeterinerHizmetler` ara tablosu ile çoka-çok ilişki kurulmuştur; her veteriner yalnızca atandığı hizmetler için randevu alabilir.
- **Randevu Çakışma Kontrolü:** `RandevuOlusturAsync` metodu, hizmetin `SureDakika` değerine göre `BitisZamani` hesaplar; klinik çalışma saatleri, veteriner müsaitliği ve `Bekliyor`/`Onaylandi` durumundaki aktif randevularla çakışma kontrolü yapar.
- **IDOR Koruması:** `HayvanVeAsiService` ve `RandevuService`, istek yapan kullanıcının `userId` ve rolünü doğrulayarak başka kullanıcılara ait kayıtlara erişimi engeller.

---

## 3. Ekran Görüntüleri

- **Ana Sayfa ve Hizmetler:**
  ![Ana Sayfa](docs/screenshots/anasayfa.png)
- **Admin Paneli (Klinik, Hizmet ve Veteriner Yönetimi):**
  ![Admin Paneli](docs/screenshots/admin-panel.png)
- **Evcil Hayvan ve Aşı Takvimi:**
  ![Evcil Hayvan ve Aşı Takvimi](docs/screenshots/evcil-hayvan-asi.png)
- **Randevu Alma ve Onaylama:**
  ![Randevu Alma ve Onaylama](docs/screenshots/randevu-yonetimi.png)
- **Admin Hizmet & Ciro Raporları:**
  ![Admin Raporlar](docs/screenshots/raporlar.png)

---

## 4. REST API Uçları ve Örnek İstek/Cevaplar

Tüm API uçları doğrudan Entity yerine **DTO** nesneleri döndürür ve ortak servis katmanını kullanır.

### 4.1. Veterinerleri Listeleme (`GET /api/veterinerler`)
Opsiyonel `uzmanlik` ve `hizmetId` parametreleriyle LINQ filtrelemesi yapar (`200 OK`).
```json
// GET /api/veterinerler?uzmanlik=Küçük&hizmetId=1
[
  {
    "id": 1,
    "applicationUserId": "...",
    "klinikId": 1,
    "klinikAdi": "Sakarya Pati Veteriner Kliniği",
    "adSoyad": "Dr. Ayşe Demir",
    "uzmanlikAlani": "Küçük Hayvan & İç Hastalıkları",
    "hizmetIdleri": [1, 2],
    "hizmetAdlari": ["Genel Muayene", "Karma Aşı"]
  }
]
```

### 4.2. Uygun Saatleri Getirme (`GET /api/veterinerler/uygun-saatler`)
Seçilen hizmet ve tarih (`yyyy-MM-dd`) için boş saat slotlarını döndürür (`200 OK`, eksik/geçersiz parametrede `400 Bad Request`).
```json
// GET /api/veterinerler/uygun-saatler?hizmetId=1&tarih=2026-12-21
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ayşe Demir",
    "uzmanlikAlani": "Küçük Hayvan & İç Hastalıkları",
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "tarih": "2026-12-21T00:00:00",
    "baslangicSaati": "09:00:00",
    "bitisSaati": "09:30:00",
    "baslangicZamani": "2026-12-21T09:00:00",
    "bitisZamani": "2026-12-21T09:30:00"
  }
]
```

### 4.3. Evcil Hayvan Aşı Takvimi (`GET /api/hayvanlar/{id}/asi-takvimi`)
İlgili evcil hayvanın geçmiş ve yaklaşan aşılarını döndürür (`200 OK`, yetkisiz erişimde `403 Forbidden`, kayıt yoksa `404 Not Found`).
```json
// GET /api/hayvanlar/1/asi-takvimi
{
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "tur": "Kedi",
  "gecmisAsilar": [
    {
      "id": 1,
      "evcilHayvanId": 1,
      "evcilHayvanAdi": "Pamuk",
      "asiAdi": "Kuduz Aşısı",
      "yapildigiTarih": "2026-06-12T00:00:00",
      "sonrakiDozTarihi": "2027-06-12T00:00:00",
      "notlar": "İlk yıllık kuduz aşısı sorunsuz uygulandı."
    }
  ],
  "yaklasanAsilar": []
}
```

### 4.4. Hizmet Ciro Raporu (`GET /api/raporlar/hizmet-ciro`)
Yalnızca `Admin` rolüne açıktır (`200 OK`, geçersiz tarih aralığında `400 Bad Request`).
```json
// GET /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
[
  {
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "randevuSayisi": 4,
    "toplamCiro": 3000.00
  }
]
```

### 4.5. Randevu Oluşturma (`POST /api/randevular`)
Başarılıysa `201 Created`, çakışma veya geçersiz veri durumunda `400 Bad Request`, yetkisiz hayvan erişiminde `403 Forbidden` döner.
```json
// POST /api/randevular
{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "baslangicZamani": "2026-12-21T10:00:00"
}
```

---

## 5. Yapay Zekâ Entegrasyonu - MCP (Model Context Protocol) Sunucusu

Proje, resmi `ModelContextProtocol.AspNetCore` paketi kullanılarak `/mcp` uç noktasından Streamable HTTP transportu ile MCP sunucusu olarak hizmet verir.

### Mimari ve Yetkilendirme
- Tüm MCP araçları (`Mcp/VeterinerMcpTools.cs`) veritabanına doğrudan erişmez; ortak servis katmanını (`IKlinikService`, `IVeterinerService`, `IHayvanVeAsiService`, `IRandevuService`) kullanır.
- `/mcp` uç noktası `McpAuthPolicy` ile korunur; hem Cookie Auth hem de `X-Api-Key` / `Authorization: Bearer <token>` başlıkları (`McpApiKeyAuthenticationHandler`) desteklenir.

### Sunulan MCP Araçları
1. `hizmetleri_listele()`: Klinikte sunulan aktif hizmetleri (`Id`, `Ad`, `SureDakika`, `UcretTL`, `Aciklama`) listeler.
2. `uygun_saatler(int hizmetId, string tarih)`: Belirli bir hizmet ve `yyyy-MM-dd` tarihindeki boş veteriner ve saat dilimlerini getirir.
3. `asi_takvimi(string hayvanAdi)`: İstek yapan kullanıcının kendi evcil hayvanları arasında `hayvanAdi` ile eşleşen hayvanın geçmiş ve yaklaşan aşı takvimini döndürür.
4. `randevu_olustur(string hayvanAdi, int hizmetId, int veterinerId, string tarihSaat)`: `yyyy-MM-dd HH:mm` formatındaki tarih/saat için kullanıcının kendi hayvanı adına `"Bekliyor"` durumunda randevu oluşturur; çakışma varsa nedenini açıklar.

### MCP Inspector Testi
```powershell
npx @modelcontextprotocol/inspector
```
- **URL:** `http://localhost:<PORT>/mcp`
- **Header:** `X-Api-Key: vet-uye-key-2026`

![MCP Inspector Testi](docs/screenshots/mcp-inspector.png)
