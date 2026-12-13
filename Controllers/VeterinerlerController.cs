using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    public class VeterinerlerController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var liste = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Details(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler.OrderBy(m => m.Gun).ThenBy(m => m.BaslangicSaati))
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();
            return View(vet);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad");
            ViewBag.Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).ToListAsync();
            return View(new VeterinerFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(VeterinerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", model.KlinikId);
                ViewBag.Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).ToListAsync();
                return View(model);
            }

            string? linkedUserId = null;
            if (!string.IsNullOrWhiteSpace(model.HesapEmail))
            {
                var u = await _userManager.FindByEmailAsync(model.HesapEmail.Trim());
                if (u == null)
                {
                    u = new ApplicationUser
                    {
                        UserName = model.HesapEmail.Trim(),
                        Email = model.HesapEmail.Trim(),
                        AdSoyad = model.AdSoyad,
                        EmailConfirmed = true,
                        ApiAnahtari = Guid.NewGuid().ToString("N")
                    };
                    await _userManager.CreateAsync(u, "sau");
                    await _userManager.AddToRoleAsync(u, "Veteriner");
                }
                linkedUserId = u.Id;
            }

            var vet = new Veteriner
            {
                KlinikId = model.KlinikId,
                AdSoyad = model.AdSoyad,
                UzmanlikAlani = model.UzmanlikAlani,
                Telefon = model.Telefon,
                ApplicationUserId = linkedUserId
            };
            _db.Veterinerler.Add(vet);
            await _db.SaveChangesAsync();

            foreach (var hid in model.SeciliHizmetIdler.Distinct())
            {
                _db.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = hid });
            }
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Veteriner hekim eklendi.";
            return RedirectToAction(nameof(Details), new { id = vet.Id });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.ApplicationUser)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", vet.KlinikId);
            ViewBag.Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).ToListAsync();

            var vm = new VeterinerFormViewModel
            {
                Id = vet.Id,
                KlinikId = vet.KlinikId,
                AdSoyad = vet.AdSoyad,
                UzmanlikAlani = vet.UzmanlikAlani,
                Telefon = vet.Telefon,
                HesapEmail = vet.ApplicationUser?.Email,
                SeciliHizmetIdler = vet.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", model.KlinikId);
                ViewBag.Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).ToListAsync();
                return View(model);
            }

            var vet = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            vet.KlinikId = model.KlinikId;
            vet.AdSoyad = model.AdSoyad;
            vet.UzmanlikAlani = model.UzmanlikAlani;
            vet.Telefon = model.Telefon;

            _db.VeterinerHizmetler.RemoveRange(vet.VeterinerHizmetler);
            foreach (var hid in model.SeciliHizmetIdler.Distinct())
            {
                _db.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = hid });
            }

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Veteriner bilgileri güncellendi.";
            return RedirectToAction(nameof(Details), new { id = vet.Id });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var vet = await _db.Veterinerler.Include(v => v.Klinik).FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();
            return View(vet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vet = await _db.Veterinerler.FindAsync(id);
            if (vet == null) return NotFound();

            _db.Veterinerler.Remove(vet);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Veteriner silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
        {
            if (bitisSaati <= baslangicSaati)
            {
                TempData["Hata"] = "Bitiş saati başlangıç saatinden büyük olmalıdır.";
                return RedirectToAction(nameof(Details), new { id = veterinerId });
            }

            _db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati
            });
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik saati eklendi.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MusaitlikSil(int id)
        {
            var musaitlik = await _db.VeterinerMusaitlikler.FindAsync(id);
            if (musaitlik == null) return NotFound();

            int vetId = musaitlik.VeterinerId;
            _db.VeterinerMusaitlikler.Remove(musaitlik);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik saati silindi.";
            return RedirectToAction(nameof(Details), new { id = vetId });
        }
    }
}
