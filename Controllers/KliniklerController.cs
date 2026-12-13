using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class KliniklerController : Controller
    {
        private readonly ApplicationDbContext _db;

        public KliniklerController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var klinikler = await _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .ToListAsync();
            return View(klinikler);
        }

        public async Task<IActionResult> Details(int id)
        {
            var klinik = await _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new Klinik());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Klinik model)
        {
            if (model.KapanisSaati <= model.AcilisSaati)
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (!ModelState.IsValid) return View(model);

            _db.Klinikler.Add(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Klinik model)
        {
            if (id != model.Id) return BadRequest();
            if (model.KapanisSaati <= model.AcilisSaati)
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (!ModelState.IsValid) return View(model);

            _db.Update(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            _db.Klinikler.Remove(klinik);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
