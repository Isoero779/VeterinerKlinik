using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class VeterinerServis : IVeterinerServis
    {
        private readonly ApplicationDbContext _db;

        public VeterinerServis(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync(int? klinikId = null, int? hizmetId = null)
        {
            var sorgu = _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .AsQueryable();

            if (klinikId.HasValue)
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);

            if (hizmetId.HasValue)
                sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));

            return await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                    Hizmetler = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null)
                        .Select(vh => vh.Hizmet!.Ad)
                        .ToList()
                })
                .ToListAsync();
        }

        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet == null)
                return new List<UygunSaatDto>();

            var gun = tarih.DayOfWeek;
            var gunBaslangic = tarih.Date;
            var gunBitis = gunBaslangic.AddDays(1);

            var veterinerler = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                .ToListAsync();

            var mevcutRandevular = await _db.Randevular
                .Where(r => r.RandevuTarihi >= gunBaslangic && r.RandevuTarihi < gunBitis && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var sonuc = new List<UygunSaatDto>();
            var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

            foreach (var vet in veterinerler)
            {
                var musaitlikler = vet.Musaitlikler.Where(m => m.Gun == gun).ToList();
                if (musaitlikler.Count == 0)
                    continue;

                var vetRandevular = mevcutRandevular.Where(r => r.VeterinerId == vet.Id).ToList();
                var bosSaatler = new List<string>();

                var klinikAcilis = vet.Klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0);
                var klinikKapanis = vet.Klinik?.KapanisSaati ?? new TimeSpan(18, 0, 0);

                foreach (var m in musaitlikler)
                {
                    var basla = m.BaslangicSaati > klinikAcilis ? m.BaslangicSaati : klinikAcilis;
                    var bitir = m.BitisSaati < klinikKapanis ? m.BitisSaati : klinikKapanis;

                    for (var saat = basla; saat + sure <= bitir; saat = saat.Add(TimeSpan.FromMinutes(30)))
                    {
                        var slotBas = gunBaslangic.Add(saat);
                        var slotBit = slotBas.Add(sure);

                        if (slotBas <= DateTime.Now)
                            continue;

                        bool cakisma = vetRandevular.Any(r =>
                        {
                            var rBas = r.RandevuTarihi;
                            var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                            return slotBas < rBit && slotBit > rBas;
                        });

                        if (!cakisma)
                            bosSaatler.Add(saat.ToString(@"hh\:mm"));
                    }
                }

                if (bosSaatler.Count > 0)
                {
                    sonuc.Add(new UygunSaatDto
                    {
                        VeterinerId = vet.Id,
                        VeterinerAdi = vet.AdSoyad,
                        UzmanlikAlani = vet.UzmanlikAlani,
                        KlinikAdi = vet.Klinik?.Ad ?? string.Empty,
                        UygunSaatler = bosSaatler
                    });
                }
            }

            return sonuc;
        }

        public async Task<List<AsiBilgiDto>> AsiTakvimiGetirAsync(string kullaniciId, bool adminVeyaVetMi, string? hayvanAdi = null, int? hayvanId = null)
        {
            var sorgu = _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .AsQueryable();

            if (!adminVeyaVetMi)
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == kullaniciId);

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);

            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var aranan = hayvanAdi.Trim().ToLower();
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower().Contains(aranan));
            }

            var bugun = DateTime.Today;
            var liste = await sorgu
                .OrderBy(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .ToListAsync();

            return liste.Select(a => new AsiBilgiDto
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                HayvanAdi = a.EvcilHayvan?.Ad ?? string.Empty,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                Durum = a.SonrakiDozTarihi == null
                    ? "Tamamlandı"
                    : (a.SonrakiDozTarihi.Value >= bugun ? "Yaklaşan Doz" : "Gecikmiş Doz"),
                Notlar = a.Notlar
            }).ToList();
        }

        public async Task<List<HizmetCiroDto>> HizmetCiroRaporuAsync()
        {
            var veriler = await _db.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != RandevuDurumu.Reddedildi)
                .GroupBy(r => new { r.HizmetId, Ad = r.Hizmet != null ? r.Hizmet.Ad : "Bilinmeyen" })
                .Select(g => new HizmetCiroDto
                {
                    HizmetId = g.Key.HizmetId,
                    HizmetAdi = g.Key.Ad,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(x => x.Ucret)
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ToListAsync();

            return veriler;
        }

        public async Task<List<EvcilHayvanOzetDto>> KullanicininHayvanlariAsync(string kullaniciId)
        {
            return await _db.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .Select(h => new EvcilHayvanOzetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    Kilo = h.Kilo
                })
                .ToListAsync();
        }

        public async Task<RandevuIslemSonuc> RandevuOlusturAsync(string kullaniciId, bool adminMi, int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarihSaat)
        {
            var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
            if (hayvan == null)
                return new RandevuIslemSonuc { Basarili = false, Mesaj = "Evcil hayvan bulunamadı." };

            if (!adminMi && hayvan.SahipId != kullaniciId)
                return new RandevuIslemSonuc { Basarili = false, Mesaj = "Sadece kendi evcil hayvanınız için randevu alabilirsiniz." };

            var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
            if (hizmet == null)
                return new RandevuIslemSonuc { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };

            var veteriner = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
                return new RandevuIslemSonuc { Basarili = false, Mesaj = "Seçilen veteriner hekim bulunamadı." };

            if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                return new RandevuIslemSonuc { Basarili = false, Mesaj = $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir." };

            if (tarihSaat <= DateTime.Now)
                return new RandevuIslemSonuc { Basarili = false, Mesaj = "Geçmiş bir tarih ve saat için randevu alınamaz." };

            var saatBas = tarihSaat.TimeOfDay;
            var saatBit = saatBas.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            if (veteriner.Klinik != null && (saatBas < veteriner.Klinik.AcilisSaati || saatBit > veteriner.Klinik.KapanisSaati))
                return new RandevuIslemSonuc { Basarili = false, Mesaj = $"Seçilen saat klinik çalışma saatleri ({veteriner.Klinik.AcilisSaati:hh\\:mm} - {veteriner.Klinik.KapanisSaati:hh\\:mm}) dışındadır." };

            var musaitlik = veteriner.Musaitlikler.FirstOrDefault(m =>
                m.Gun == tarihSaat.DayOfWeek && saatBas >= m.BaslangicSaati && saatBit <= m.BitisSaati);

            if (musaitlik == null)
                return new RandevuIslemSonuc { Basarili = false, Mesaj = $"{veteriner.AdSoyad} seçilen gün ve saatte müsait değildir." };

            var yeniBit = tarihSaat.AddMinutes(hizmet.SureDakika);
            var gunBas = tarihSaat.Date;
            var gunBit = gunBas.AddDays(1);

            var ayniGunRandevular = await _db.Randevular
                .Where(r => r.VeterinerId == veterinerId && r.RandevuTarihi >= gunBas && r.RandevuTarihi < gunBit && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var cakisan = ayniGunRandevular.FirstOrDefault(r =>
            {
                var rBas = r.RandevuTarihi;
                var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                return tarihSaat < rBit && yeniBit > rBas;
            });

            if (cakisan != null)
            {
                return new RandevuIslemSonuc
                {
                    Basarili = false,
                    Mesaj = $"Randevu çakışması: {veteriner.AdSoyad} için {cakisan.RandevuTarihi:HH:mm} - {cakisan.RandevuTarihi.AddMinutes(cakisan.SureDakika):HH:mm} arasında başka bir randevu bulunmaktadır."
                };
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = tarihSaat,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturulmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return new RandevuIslemSonuc
            {
                Basarili = true,
                Mesaj = "Randevu 'Bekliyor' durumunda oluşturuldu.",
                Randevu = new RandevuDto
                {
                    Id = randevu.Id,
                    EvcilHayvanAdi = hayvan.Ad,
                    VeterinerAdi = veteriner.AdSoyad,
                    HizmetAdi = hizmet.Ad,
                    TarihSaat = randevu.RandevuTarihi.ToString("yyyy-MM-dd HH:mm"),
                    SureDakika = randevu.SureDakika,
                    Ucret = randevu.Ucret,
                    Durum = randevu.Durum.ToString()
                }
            };
        }
    }
}
