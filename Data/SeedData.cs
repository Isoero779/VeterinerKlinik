using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    public static class SeedData
    {
        public static async Task BaslatAsync(IServiceProvider servisler)
        {
            using var scope = servisler.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await db.Database.MigrateAsync();

            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            // Admin kullanicisi (ogrencinumarasi@sakarya.edu.tr / sau)
            var adminEmail = "b241210105@sakarya.edu.tr";
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "İsmet Erdem Alper (Admin)",
                    EmailConfirmed = true,
                    ApiAnahtari = "admin-vet-token-b241210105"
                };
                await userManager.CreateAsync(admin, "sau");
                await userManager.AddToRoleAsync(admin, "Admin");
            }

            if (await db.Klinikler.AnyAsync())
                return;

            var klinik1 = new Klinik
            {
                Ad = "PatiDostu Merkez Veteriner Kliniği",
                Adres = "Serdivan Cad. No: 42, Sakarya",
                Telefon = "0264 555 01 01",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            };
            var klinik2 = new Klinik
            {
                Ad = "Adapazarı Egzotik & Cerrahi Kliniği",
                Adres = "Çark Cad. No: 118, Sakarya",
                Telefon = "0264 555 02 02",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            db.Klinikler.AddRange(klinik1, klinik2);
            await db.SaveChangesAsync();

            var muayene = new Hizmet { KlinikId = klinik1.Id, Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel muayene ve kontrol", SureDakika = 30, Ucret = 600 };
            var asi = new Hizmet { KlinikId = klinik1.Id, Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz veya parazit aşısı", SureDakika = 30, Ucret = 750 };
            var dis = new Hizmet { KlinikId = klinik1.Id, Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği", SureDakika = 60, Ucret = 1800 };
            var tiras = new Hizmet { KlinikId = klinik1.Id, Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi, banyo ve tırnak bakımı", SureDakika = 60, Ucret = 900 };
            var kisir = new Hizmet { KlinikId = klinik2.Id, Ad = "Kısırlaştırma", Aciklama = "Cerrahi kısırlaştırma operasyonu", SureDakika = 90, Ucret = 4500 };
            db.Hizmetler.AddRange(muayene, asi, dis, tiras, kisir);
            await db.SaveChangesAsync();

            // Veteriner kullanici hesaplari
            async Task<ApplicationUser> VetKullaniciOlustur(string email, string adSoyad, string token)
            {
                var u = await userManager.FindByEmailAsync(email);
                if (u == null)
                {
                    u = new ApplicationUser { UserName = email, Email = email, AdSoyad = adSoyad, EmailConfirmed = true, ApiAnahtari = token };
                    await userManager.CreateAsync(u, "sau");
                    await userManager.AddToRoleAsync(u, "Veteriner");
                }
                return u;
            }

            var vUser1 = await VetKullaniciOlustur("ahmet.vet@klinik.com", "Vet. Hek. Ahmet Yılmaz", "vet-ahmet-token-101");
            var vUser2 = await VetKullaniciOlustur("elif.vet@klinik.com", "Vet. Hek. Elif Kaya", "vet-elif-token-102");
            var vUser3 = await VetKullaniciOlustur("can.vet@klinik.com", "Vet. Hek. Can Demir", "vet-can-token-103");

            var vet1 = new Veteriner { KlinikId = klinik1.Id, ApplicationUserId = vUser1.Id, AdSoyad = "Vet. Hek. Ahmet Yılmaz", UzmanlikAlani = "Küçük Hayvan & İç Hastalıkları", Telefon = "0532 111 22 33" };
            var vet2 = new Veteriner { KlinikId = klinik1.Id, ApplicationUserId = vUser2.Id, AdSoyad = "Vet. Hek. Elif Kaya", UzmanlikAlani = "Dermatoloji & Bakım", Telefon = "0533 222 33 44" };
            var vet3 = new Veteriner { KlinikId = klinik2.Id, ApplicationUserId = vUser3.Id, AdSoyad = "Vet. Hek. Can Demir", UzmanlikAlani = "Cerrahi & Egzotik Hayvan", Telefon = "0534 333 44 55" };
            db.Veterinerler.AddRange(vet1, vet2, vet3);
            await db.SaveChangesAsync();

            db.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = muayene.Id },
                new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = asi.Id },
                new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = dis.Id },
                new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = muayene.Id },
                new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = asi.Id },
                new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = tiras.Id },
                new VeterinerHizmet { VeterinerId = vet3.Id, HizmetId = kisir.Id }
            );

            // Hafta ici + Cumartesi musaitlikler
            DayOfWeek[] gunler = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
            foreach (var g in gunler)
            {
                db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik { VeterinerId = vet1.Id, Gun = g, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(17, 0, 0) });
                db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik { VeterinerId = vet2.Id, Gun = g, BaslangicSaati = new TimeSpan(10, 0, 0), BitisSaati = new TimeSpan(18, 0, 0) });
                db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik { VeterinerId = vet3.Id, Gun = g, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(18, 0, 0) });
            }
            await db.SaveChangesAsync();

            // Ornek Uye (Hayvan Sahibi)
            var uyeEmail = "uye@klinik.com";
            var uye = await userManager.FindByEmailAsync(uyeEmail);
            if (uye == null)
            {
                uye = new ApplicationUser
                {
                    UserName = uyeEmail,
                    Email = uyeEmail,
                    AdSoyad = "Zeynep Demir",
                    EmailConfirmed = true,
                    ApiAnahtari = "uye-zeynep-token-201"
                };
                await userManager.CreateAsync(uye, "sau");
                await userManager.AddToRoleAsync(uye, "Uye");
            }

            var pamuk = new EvcilHayvan
            {
                SahipId = uye.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Van Kedisi",
                DogumTarihi = DateTime.Today.AddYears(-2),
                Kilo = 4.2
            };
            var boncuk = new EvcilHayvan
            {
                SahipId = uye.Id,
                Ad = "Boncuk",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                DogumTarihi = DateTime.Today.AddYears(-3),
                Kilo = 26.5
            };
            db.EvcilHayvanlar.AddRange(pamuk, boncuk);
            await db.SaveChangesAsync();

            db.AsiKayitlari.AddRange(
                new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Karma Aşı (FVRCP)", YapildigiTarih = DateTime.Today.AddMonths(-11), SonrakiDozTarihi = DateTime.Today.AddDays(18), Notlar = "İlk yıllık tekrar yaklaşıyor." },
                new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = DateTime.Today.AddMonths(-6), SonrakiDozTarihi = DateTime.Today.AddMonths(6), Notlar = "Sorunsuz uygulandı." },
                new AsiKaydi { EvcilHayvanId = boncuk.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = DateTime.Today.AddMonths(-10), SonrakiDozTarihi = DateTime.Today.AddMonths(2), Notlar = "İkinci doz hatırlatması." }
            );

            var yarin = DateTime.Today.AddDays(1);
            if (yarin.DayOfWeek == DayOfWeek.Sunday) yarin = yarin.AddDays(1);

            db.Randevular.AddRange(
                new Randevu
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vet1.Id,
                    HizmetId = muayene.Id,
                    RandevuTarihi = DateTime.Today.AddDays(-10).AddHours(10),
                    SureDakika = muayene.SureDakika,
                    Ucret = muayene.Ucret,
                    Durum = RandevuDurumu.Tamamlandi,
                    MuayeneNotu = "Genel durumu çok iyi, kulak ve diş kontrolü normal."
                },
                new Randevu
                {
                    EvcilHayvanId = boncuk.Id,
                    VeterinerId = vet1.Id,
                    HizmetId = asi.Id,
                    RandevuTarihi = yarin.AddHours(10),
                    SureDakika = asi.SureDakika,
                    Ucret = asi.Ucret,
                    Durum = RandevuDurumu.Onaylandi
                },
                new Randevu
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vet2.Id,
                    HizmetId = tiras.Id,
                    RandevuTarihi = yarin.AddHours(14),
                    SureDakika = tiras.SureDakika,
                    Ucret = tiras.Ucret,
                    Durum = RandevuDurumu.Bekliyor
                }
            );
            await db.SaveChangesAsync();
        }
    }
}
