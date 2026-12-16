using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class RaporlarController : Controller
    {
        private readonly ApplicationDbContext _db;

        public RaporlarController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Hizmetler = new SelectList(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad");
            return View();
        }
    }
}
