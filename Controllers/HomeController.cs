using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using System.Diagnostics;

namespace VeterinerKlinik.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.KlinikSayisi = await _db.Klinikler.CountAsync();
            ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
            ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync();
            var hizmetler = await _db.Hizmetler.Include(h => h.Klinik).Take(6).ToListAsync();
            return View(hizmetler);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
