# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210105
- **Adı Soyadı:** İsmet Erdem Alper
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub Deposu:** https://github.com/Isoero779/VeterinerKlinik

---

## 1. Proje Hakkında

Bu projede **ASP.NET Core MVC (.NET 10 LTS)** kullanarak bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** geliştirdim. Hayvan sahiplerinin sisteme üye olup evcil hayvanlarını ve aşı geçmişlerini takip edebildiği, veteriner hekimlerin çalışma ve müsaitlik saatlerine göre çakışmasız randevu alınabilen bir web uygulaması kurdum. Ayrıca aynı servis katmanını kullanan **REST API** uçları ve yapay zekâ asistanlarının bağlanabileceği **MCP (Model Context Protocol)** araçlarını da projeye ekledim.

### Kullandığım Teknolojiler
- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

### Varsayılan Roller ve Giriş Bilgileri (Şifre: `sau`)
- **Admin:** `b241210105@sakarya.edu.tr`
- **Veteriner:** `ahmet.vet@klinik.com`, `elif.vet@klinik.com`, `can.vet@klinik.com`
- **Üye (Hayvan Sahibi):** `uye@klinik.com` (içinde `Pamuk` ve `Boncuk` kayıtları hazır gelir; ayrıca `/Hesap/Kayit` sayfasından yeni üye olunabilir)

---

## 2. Veritabanı Modeli (ER Diyagramı)

Projede klinik, hizmet, veteriner, müsaitlik, evcil hayvan, aşı kaydı ve randevu tablolarını Code First ile aşağıdaki ilişkilerle oluşturdum:

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlik"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "kapsar"
    ApplicationUser ||--o{ EvcilHayvan : "sahiptir"
    ApplicationUser ||--o| Veteriner : "hesabi"
    EvcilHayvan ||--o{ AsiKaydi : "asilari"
    EvcilHayvan ||--o{ Randevu : "randevulari"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "hizmeti"
```

---

## 3. Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](docs/screenshots/anasayfa.png)

### Giriş Ekranı
![Giriş Ekranı](docs/screenshots/giris.png)

### Veteriner Hekimler
![Veteriner Hekimler](docs/screenshots/veterinerler.png)

### Randevu Oluşturma (Çakışma Kontrollü)
![Randevu Oluşturma](docs/screenshots/randevu.png)

### Raporlar ve REST API Ekranı
![Raporlar ve REST API](docs/screenshots/raporlar.png)

---

## 4. REST API Uçları

REST API tarafında tüm iş kurallarını `IVeterinerServis` üzerinden çalıştırdım ve entity yerine DTO döndürdüm:

| Metot | Uç | Yetki | Ne Yaptım |
|---|---|---|---|
| `GET` | `/api/veterinerler?klinikId=&hizmetId=` | Herkese açık | LINQ ile filtrelenmiş veteriner listesini döndürdüm (`VeterinerDto`) |
| `GET` | `/api/uygun-saatler?hizmetId=1&tarih=2026-12-10` | Herkese açık | Hizmet süresi ve mevcut randevulara göre boş saatleri hesapladım |
| `GET` | `/api/asilar?hayvanAdi=Pamuk` | Giriş / `X-Api-Key` | Kullanıcının evcil hayvanına ait geçmiş ve yaklaşan aşıları getirdim |
| `GET` | `/api/rapor/hizmet-ciro` | `Admin`, `Veteriner` | LINQ `GroupBy` ile hizmet bazlı randevu sayısı ve ciro raporu çıkardım |
| `POST` | `/api/randevular` | Giriş / `X-Api-Key` | Çakışma kontrolü yaparak randevu oluşturdum (`201 Created` / `400 BadRequest`) |

**Örnek İstek (`GET /api/uygun-saatler?hizmetId=1&tarih=2026-12-10`):**
```json
[
  {
    "veterinerId": 1,
    "veterinerAdi": "Vet. Hek. Ahmet Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan & İç Hastalıkları",
    "klinikAdi": "PatiDostu Merkez Veteriner Kliniği",
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00"]
  }
]
```

---

## 5. MCP (Model Context Protocol) Entegrasyonu

`/mcp` ucunda `ModelContextProtocol.AspNetCore` (`2.4.1`) kullanarak yetkilendirmeyle (Cookie veya `X-Api-Key` başlığı) korunan 4 araç yazdım:

- `evcil_hayvanlarim()`: Giriş yapan kullanıcının kendi evcil hayvanlarını listeler.
- `uygun_saatler(hizmetId, tarih)`: Seçilen hizmet ve tarih için uygun hekim ve saatleri döner.
- `asi_takvimi(hayvanAdi)`: Kullanıcının kendi evcil hayvanına ait geçmiş ve yaklaşan aşıları getirir (*"Pamuk'un bir sonraki aşısı ne zaman?"*).
- `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, tarihSaat)`: `Bekliyor` durumunda yeni randevu oluşturur; çakışma varsa sebebini döner.

### MCP İstemcisi Test Örneği

`POST /mcp` ucuna `X-Api-Key` başlığı (`uye-zeynep-token-201`) ile bağlanarak `tools/list` ve `asi_takvimi` aracını çağırdığımda yalnızca ilgili kullanıcının **Pamuk** isimli kedisinin aşı kayıtlarını döndürdü:

![MCP İstemci Testi](docs/screenshots/mcp_test.png)

```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": { "hayvanAdi": "Pamuk" }
  }
}
```
