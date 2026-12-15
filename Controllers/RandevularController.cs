using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IVeterinerServis _servis;

        public RandevularController(ApplicationDbContext db, IVeterinerServis servis)
        {
            _db = db;
            _servis = servis;
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        public async Task<IActionResult> Index()
        {
            var userId = CurrentUserId();
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (User.IsInRole("Admin"))
            {
                // Admin tum randevulari gorur
            }
            else if (User.IsInRole("Veteriner"))
            {
                sorgu = sorgu.Where(r => r.Veteriner != null && r.Veteriner.ApplicationUserId == userId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);
            }

            var liste = await sorgu.OrderByDescending(r => r.RandevuTarihi).ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Details(int id)
        {
            var r = await _db.Randevular
                .Include(x => x.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(x => x.Veteriner)
                .Include(x => x.Hizmet)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (r == null) return NotFound();

            var userId = CurrentUserId();
            bool yetkili = User.IsInRole("Admin")
                || (User.IsInRole("Veteriner") && r.Veteriner?.ApplicationUserId == userId)
                || r.EvcilHayvan?.SahipId == userId;

            if (!yetkili) return Forbid();
            return View(r);
        }

        private async Task FormListeleriniDoldurAsync(RandevuOlusturViewModel? vm = null)
        {
            var userId = CurrentUserId();
            var hayvanSorgu = _db.EvcilHayvanlar.AsQueryable();
            if (!User.IsInRole("Admin"))
                hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);

            ViewBag.Hayvanlar = new SelectList(await hayvanSorgu.OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad", vm?.EvcilHayvanId);
            ViewBag.Hizmetler = new SelectList(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad", vm?.HizmetId);
            ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(), "Id", "AdSoyad", vm?.VeterinerId);
        }

        public async Task<IActionResult> Create()
        {
            var vm = new RandevuOlusturViewModel();
            await FormListeleriniDoldurAsync(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RandevuOlusturViewModel model)
        {
            if (!TimeSpan.TryParse(model.Saat, out var saat))
                ModelState.AddModelError("Saat", "Geçerli bir saat giriniz (Örn: 10:30).");

            if (!ModelState.IsValid)
            {
                await FormListeleriniDoldurAsync(model);
                return View(model);
            }

            var tarihSaat = model.Tarih.Date.Add(saat);
            var sonuc = await _servis.RandevuOlusturAsync(
                CurrentUserId(),
                User.IsInRole("Admin"),
                model.EvcilHayvanId,
                model.VeterinerId,
                model.HizmetId,
                tarihSaat);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                await FormListeleriniDoldurAsync(model);
                return View(model);
            }

            TempData["Mesaj"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, string? muayeneNotu)
        {
            var randevu = await _db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.Veteriner?.ApplicationUserId != CurrentUserId())
                return Forbid();

            randevu.Durum = yeniDurum;
            if (!string.IsNullOrWhiteSpace(muayeneNotu))
                randevu.MuayeneNotu = muayeneNotu.Trim();

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"Randevu durumu '{yeniDurum}' olarak güncellendi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var r = await _db.Randevular
                .Include(x => x.EvcilHayvan)
                .Include(x => x.Veteriner)
                .Include(x => x.Hizmet)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound();

            if (!User.IsInRole("Admin") && r.EvcilHayvan?.SahipId != CurrentUserId())
                return Forbid();

            return View(r);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var r = await _db.Randevular.Include(x => x.EvcilHayvan).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound();

            if (!User.IsInRole("Admin") && r.EvcilHayvan?.SahipId != CurrentUserId())
                return Forbid();

            _db.Randevular.Remove(r);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
