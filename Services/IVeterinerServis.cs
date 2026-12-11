using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public interface IVeterinerServis
    {
        Task<List<VeterinerDto>> TumVeterinerleriGetirAsync(int? klinikId = null, int? hizmetId = null);
        Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<List<AsiBilgiDto>> AsiTakvimiGetirAsync(string kullaniciId, bool adminVeyaVetMi, string? hayvanAdi = null, int? hayvanId = null);
        Task<List<HizmetCiroDto>> HizmetCiroRaporuAsync();
        Task<List<EvcilHayvanOzetDto>> KullanicininHayvanlariAsync(string kullaniciId);
        Task<RandevuIslemSonuc> RandevuOlusturAsync(string kullaniciId, bool adminMi, int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarihSaat);
    }
}
