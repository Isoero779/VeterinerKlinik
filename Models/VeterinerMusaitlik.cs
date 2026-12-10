using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Required]
        [Display(Name = "Başlangıç Saati")]
        [DataType(DataType.Time)]
        public TimeSpan BaslangicSaati { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        [Display(Name = "Bitiş Saati")]
        [DataType(DataType.Time)]
        public TimeSpan BitisSaati { get; set; } = new TimeSpan(17, 0, 0);
    }
}
