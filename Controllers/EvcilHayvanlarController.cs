using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanlarController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanlarController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsStaff() => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        public async Task<IActionResult> Index()
        {
            var userId = CurrentUserId();
            var sorgu = _db.EvcilHayvanlar
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .AsQueryable();

            if (!IsStaff())
                sorgu = sorgu.Where(h => h.SahipId == userId);

            return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await _db.EvcilHayvanlar
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(h => h.Randevular.OrderByDescending(r => r.RandevuTarihi))
                    .ThenInclude(r => r.Veteriner)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();
            if (!IsStaff() && hayvan.SahipId != CurrentUserId()) return Forbid();

            return View(hayvan);
        }

        public IActionResult Create()
        {
            return View(new EvcilHayvan());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EvcilHayvan model, IFormFile? foto)
        {
            ModelState.Remove("SahipId");
            if (!ModelState.IsValid) return View(model);

            model.SahipId = CurrentUserId();
            if (foto != null && foto.Length > 0)
            {
                model.FotoYolu = await FotoKaydetAsync(foto);
            }

            _db.EvcilHayvanlar.Add(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != CurrentUserId()) return Forbid();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EvcilHayvan model, IFormFile? foto)
        {
            if (id != model.Id) return BadRequest();
            var mevcut = await _db.EvcilHayvanlar.FindAsync(id);
            if (mevcut == null) return NotFound();
            if (!User.IsInRole("Admin") && mevcut.SahipId != CurrentUserId()) return Forbid();

            ModelState.Remove("SahipId");
            if (!ModelState.IsValid) return View(model);

            mevcut.Ad = model.Ad;
            mevcut.Tur = model.Tur;
            mevcut.Irk = model.Irk;
            mevcut.DogumTarihi = model.DogumTarihi;
            mevcut.Kilo = model.Kilo;
            if (foto != null && foto.Length > 0)
            {
                mevcut.FotoYolu = await FotoKaydetAsync(foto);
            }

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != CurrentUserId()) return Forbid();

            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != CurrentUserId()) return Forbid();

            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> FotoKaydetAsync(IFormFile foto)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);
            var dosyaAdi = Guid.NewGuid().ToString("N") + Path.GetExtension(foto.FileName);
            var tamYol = Path.Combine(klasor, dosyaAdi);
            using var akis = new FileStream(tamYol, FileMode.Create);
            await foto.CopyToAsync(akis);
            return "/uploads/" + dosyaAdi;
        }
    }
}
