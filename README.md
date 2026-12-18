# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210105
- **Adı Soyadı:** İsmet Erdem Alper
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub Deposu:** https://github.com/Isoero779/VeterinerKlinik

---

## 1. Proje Hakkında

Küçük veteriner kliniklerinde randevular genelde telefonla ya da defter üzerinden alınıyor, bu yüzden aynı hekime aynı saate iki randevu yazılabiliyor ya da hayvan sahipleri kedisinin, köpeğinin bir sonraki aşı tarihini unutabiliyor. Bu ödevde bu iki sorunu çözmek için ASP.NET Core MVC (.NET 10 LTS) ile bir randevu ve hasta takip sistemi yazdım. Hayvan sahibi sisteme kayıt olup kendi hayvanlarını ekleyebiliyor, geçmiş ve yaklaşan aşılarını görebiliyor, hekimlerin çalışma saatine göre boş bir vakit seçip randevu alabiliyor.

Veri tabanı tarafında Code First yaklaşımıyla EF Core ve SQLite kullandım. Üyelik ve rol işlerini ASP.NET Core Identity ile `Admin`, `Veteriner` ve `Uye` olarak üçe ayırdım. Arayüzü Bootstrap 5 ile sade tuttum. İş kurallarını (boş saat hesaplama, süreye göre çakışma kontrolü, aşı listeleme, ciro raporu) tek bir `VeterinerServis` sınıfında topladım ki hem MVC sayfaları, hem REST API uçları hem de `ModelContextProtocol.AspNetCore` ile eklediğim MCP sunucusu aynı yerden çalışsın.

Sistemi denerken uğraşmamak için ilk açılışta örnek klinikler, hekimler, `Pamuk` ve `Boncuk` isimli iki hayvan ve demo kullanıcıları otomatik ekledim (hepsinin şifresi `sau`):
- **Admin:** `b241210105@sakarya.edu.tr`
- **Veteriner:** `ahmet.vet@klinik.com`, `elif.vet@klinik.com`, `can.vet@klinik.com`
- **Üye:** `uye@klinik.com` (isteyen `/Hesap/Kayit` sayfasından yeni hesap da açabilir)

---

## 2. Veritabanı Modeli (ER Diyagramı)

Tabloları Code First ile `ApplicationDbContext` içinde kurdum. Bir veteriner birden fazla hizmet verebildiği ve bir hizmeti birden fazla hekim yapabildiği için araya `VeterinerHizmet` tablosunu koydum. `Randevu` tablosunda ise `HizmetId` yanında `SureDakika` ve `Ucret` alanlarını da ayrı tuttum; böylece ileride bir muayenenin ücreti veya süresi güncellenirse daha önce alınmış randevuların eski bilgisi değişmiyor.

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

REST API tarafında doğrudan veritabanı entity'lerini dışarı açmadım, döngüsel referans hatası çıkmasın ve gereksiz kullanıcı alanları dönmesin diye `Dtos.cs` içindeki DTO sınıflarını kullandım. Çakışma hesabında sadece başlangıç saatine değil hizmetin `SureDakika` değerine de baktım; örneğin saat `11:00`'de 30 dakikalık bir randevu varsa, 60 dakikalık başka bir işlem için `10:30` saati de otomatik olarak kapanıyor.

| Metot | Uç | Yetki | Açıklama |
|---|---|---|---|
| `GET` | `/api/veterinerler?klinikId=&hizmetId=` | Herkese açık | Klinik veya hizmete göre filtrelenmiş hekim listesini (`VeterinerDto`) döner |
| `GET` | `/api/uygun-saatler?hizmetId=1&tarih=2026-12-10` | Herkese açık | Hekimin çalışma günü, hizmet süresi ve mevcut randevulara bakıp boş saatleri çıkarır |
| `GET` | `/api/asilar?hayvanAdi=Pamuk` | Giriş / `X-Api-Key` | Sadece istek atan kullanıcının kendi hayvanına ait geçmiş ve sonraki aşıları getirir |
| `GET` | `/api/rapor/hizmet-ciro` | `Admin`, `Veteriner` | LINQ `GroupBy` ile her hizmetten kaç randevu alındığını ve toplam ciroyu hesaplar |
| `POST` | `/api/randevular` | Giriş / `X-Api-Key` | Müsaitlik ve çakışma kontrolü yapıp `Bekliyor` durumunda randevu açar (`201` / `400`) |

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

`/mcp` adresinde `ModelContextProtocol.AspNetCore` paketini kullanarak dışarıdan bir yapay zekâ istemcisinin çağırabileceği 4 araç hazırladım. Dış istemciler tarayıcı çerezi (Cookie) tutmadığı için `ApiAnahtariAuthenticationHandler` sınıfını yazdım; böylece hem tarayıcı oturumuyla hem de `X-Api-Key` başlığıyla giriş yapılabiliyor. Araçların hepsi doğrudan `IVeterinerServis` üzerinden çalışıyor ve kullanıcı kendi `ApiAnahtari` değeriyle yalnızca kendi hayvanlarını görebiliyor:

- `evcil_hayvanlarim()`: Giriş yapan kullanıcının kayıtlı evcil hayvanlarını döner.
- `uygun_saatler(hizmetId, tarih)`: Seçilen hizmet ve tarih için uygun hekim ve boş saatleri listeler.
- `asi_takvimi(hayvanAdi)`: Kullanıcının kendi hayvanının geçmiş ve yaklaşan aşılarını getirir.
- `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, tarihSaat)`: `Bekliyor` durumunda yeni randevu oluşturur; saat doluysa veya hekim o gün çalışmıyorsa sebebini döner.

### MCP İstemcisi Test Örneği

`POST /mcp` ucuna `X-Api-Key` başlığıyla (`uye-zeynep-token-201`) bağlanıp önce `tools/list`, ardından `asi_takvimi` aracını `Pamuk` parametresiyle çağırdığımda yalnızca ilgili üyenin kendi kedisine ait aşı kayıtları geldi:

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
