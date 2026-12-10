using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk zorunludur.")]
        [StringLength(60)]
        [Display(Name = "Irk")]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double Kilo { get; set; } = 3.5;

        [StringLength(260)]
        [Display(Name = "Fotoğraf")]
        public string? FotoYolu { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
