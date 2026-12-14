using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class AsiKayitlariController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AsiKayitlariController(ApplicationDbContext db)
        {
            _db = db;
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsStaff() => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        private async Task<List<EvcilHayvan>> YetkiliHayvanlarAsync()
        {
            var userId = CurrentUserId();
            var sorgu = _db.EvcilHayvanlar.AsQueryable();
            if (!IsStaff())
                sorgu = sorgu.Where(h => h.SahipId == userId);
            return await sorgu.OrderBy(h => h.Ad).ToListAsync();
        }

        public async Task<IActionResult> Index(int? hayvanId)
        {
            var userId = CurrentUserId();
            var sorgu = _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .AsQueryable();

            if (!IsStaff())
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);

            var liste = await sorgu.OrderByDescending(a => a.YapildigiTarih).ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Create(int? hayvanId)
        {
            var hayvanlar = await YetkiliHayvanlarAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", hayvanId);
            return View(new AsiKaydi { EvcilHayvanId = hayvanId ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsiKaydi model)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            if (hayvan == null)
                ModelState.AddModelError("EvcilHayvanId", "Geçerli bir evcil hayvan seçiniz.");
            else if (!IsStaff() && hayvan.SahipId != CurrentUserId())
                return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.Hayvanlar = new SelectList(await YetkiliHayvanlarAsync(), "Id", "Ad", model.EvcilHayvanId);
                return View(model);
            }

            _db.AsiKayitlari.Add(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı eklendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null) return NotFound();
            if (!IsStaff() && asi.EvcilHayvan?.SahipId != CurrentUserId()) return Forbid();

            ViewBag.Hayvanlar = new SelectList(await YetkiliHayvanlarAsync(), "Id", "Ad", asi.EvcilHayvanId);
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AsiKaydi model)
        {
            if (id != model.Id) return BadRequest();
            var mevcut = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
            if (mevcut == null) return NotFound();
            if (!IsStaff() && mevcut.EvcilHayvan?.SahipId != CurrentUserId()) return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.Hayvanlar = new SelectList(await YetkiliHayvanlarAsync(), "Id", "Ad", model.EvcilHayvanId);
                return View(model);
            }

            mevcut.EvcilHayvanId = model.EvcilHayvanId;
            mevcut.AsiAdi = model.AsiAdi;
            mevcut.YapildigiTarih = model.YapildigiTarih;
            mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi;
            mevcut.Notlar = model.Notlar;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null) return NotFound();
            if (!IsStaff() && asi.EvcilHayvan?.SahipId != CurrentUserId()) return Forbid();
            return View(asi);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null) return NotFound();
            if (!IsStaff() && asi.EvcilHayvan?.SahipId != CurrentUserId()) return Forbid();

            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
