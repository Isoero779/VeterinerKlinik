using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpTools
    {
        private readonly IVeterinerServis _servis;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VeterinerMcpTools(IVeterinerServis servis, IHttpContextAccessor httpContextAccessor)
        {
            _servis = servis;
            _httpContextAccessor = httpContextAccessor;
        }

        private (string? userId, bool adminMi, bool vetMi) KullaniciBilgisi()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return (null, false, false);

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var adminMi = user.IsInRole("Admin");
            var vetMi = user.IsInRole("Veteriner");
            return (userId, adminMi, vetMi);
        }

        [McpServerTool(Name = "evcil_hayvanlarim")]
        [Description("Giriş yapmış kullanıcının kayıtlı evcil hayvanlarını listeler.")]
        public async Task<string> EvcilHayvanlarimAsync()
        {
            var (userId, _, _) = KullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen geçerli bir kullanıcı oturumu veya X-Api-Key gönderin.";

            var hayvanlar = await _servis.KullanicininHayvanlariAsync(userId);
            return JsonSerializer.Serialize(hayvanlar, new JsonSerializerOptions { WriteIndented = true });
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir hizmet ve tarih (yyyy-MM-dd) için boş olan veteriner hekimleri ve saat aralıklarını listeler.")]
        public async Task<string> UygunSaatlerAsync(
            [Description("Hizmet ID değeri")] int hizmetId,
            [Description("Tarih (yyyy-MM-dd formatında, örn: 2026-12-10)")] string tarih)
        {
            var (userId, _, _) = KullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen geçerli bir kullanıcı oturumu veya X-Api-Key gönderin.";

            if (!DateTime.TryParse(tarih, out var parsedTarih))
                return "Geçersiz tarih formatı. Örnek format: 2026-12-10";

            var sonuc = await _servis.UygunSaatleriGetirAsync(hizmetId, parsedTarih);
            return JsonSerializer.Serialize(sonuc, new JsonSerializerOptions { WriteIndented = true });
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döner. Örnek: Pamuk.")]
        public async Task<string> AsiTakvimiAsync(
            [Description("Evcil hayvan adı (örn: Pamuk)")] string hayvanAdi)
        {
            var (userId, adminMi, vetMi) = KullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen geçerli bir kullanıcı oturumu veya X-Api-Key gönderin.";

            var asilar = await _servis.AsiTakvimiGetirAsync(userId, adminMi || vetMi, hayvanAdi, null);
            return JsonSerializer.Serialize(asilar, new JsonSerializerOptions { WriteIndented = true });
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Bekliyor durumunda yeni randevu oluşturur; çakışma veya uygunsuzluk varsa nedenini açıklar.")]
        public async Task<string> RandevuOlusturAsync(
            [Description("Evcil hayvan ID")] int evcilHayvanId,
            [Description("Veteriner hekim ID")] int veterinerId,
            [Description("Hizmet ID")] int hizmetId,
            [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm, örn: 2026-12-10 11:00)")] string tarihSaat)
        {
            var (userId, adminMi, _) = KullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
                return "Yetkisiz erişim: Lütfen geçerli bir kullanıcı oturumu veya X-Api-Key gönderin.";

            if (!DateTime.TryParse(tarihSaat, out var parsedTarihSaat))
                return "Geçersiz tarih/saat formatı. Örnek format: 2026-12-10 11:00";

            var sonuc = await _servis.RandevuOlusturAsync(userId, adminMi, evcilHayvanId, veterinerId, hizmetId, parsedTarihSaat);
            return JsonSerializer.Serialize(sonuc, new JsonSerializerOptions { WriteIndented = true });
        }
    }
}
