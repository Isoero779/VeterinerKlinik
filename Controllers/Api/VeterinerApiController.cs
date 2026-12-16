using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    [Route("api")]
    [ApiController]
    public class VeterinerApiController : ControllerBase
    {
        private readonly IVeterinerServis _servis;

        public VeterinerApiController(IVeterinerServis servis)
        {
            _servis = servis;
        }

        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> Veterinerler([FromQuery] int? klinikId, [FromQuery] int? hizmetId)
        {
            var liste = await _servis.TumVeterinerleriGetirAsync(klinikId, hizmetId);
            return Ok(liste);
        }

        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId giriniz." });

            var hedefTarih = tarih ?? DateTime.Today.AddDays(1);
            var saatler = await _servis.UygunSaatleriGetirAsync(hizmetId, hedefTarih);
            return Ok(saatler);
        }

        [Authorize]
        [HttpGet("asilar")]
        public async Task<ActionResult<List<AsiBilgiDto>>> Asilar([FromQuery] string? hayvanAdi, [FromQuery] int? hayvanId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            bool yetkili = User.IsInRole("Admin") || User.IsInRole("Veteriner");
            var liste = await _servis.AsiTakvimiGetirAsync(userId, yetkili, hayvanAdi, hayvanId);
            return Ok(liste);
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpGet("rapor/hizmet-ciro")]
        public async Task<ActionResult<List<HizmetCiroDto>>> HizmetCiro()
        {
            var rapor = await _servis.HizmetCiroRaporuAsync();
            return Ok(rapor);
        }

        [Authorize]
        [HttpPost("randevular")]
        public async Task<ActionResult<RandevuIslemSonuc>> RandevuOlustur([FromBody] RandevuOlusturIstekDto istek)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            bool adminMi = User.IsInRole("Admin");

            var sonuc = await _servis.RandevuOlusturAsync(
                userId,
                adminMi,
                istek.EvcilHayvanId,
                istek.VeterinerId,
                istek.HizmetId,
                istek.RandevuTarihi);

            if (!sonuc.Basarili)
                return BadRequest(sonuc);

            return CreatedAtAction(nameof(RandevuOlustur), new { id = sonuc.Randevu?.Id }, sonuc);
        }
    }
}
