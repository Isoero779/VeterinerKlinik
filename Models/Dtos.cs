using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new List<string>();
    }

    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public List<string> UygunSaatler { get; set; } = new List<string>();
    }

    public class AsiBilgiDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public string YapildigiTarih { get; set; } = string.Empty;
        public string? SonrakiDozTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string? Notlar { get; set; }
    }

    public class HizmetCiroDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class EvcilHayvanOzetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public double Kilo { get; set; }
    }

    public class RandevuOlusturIstekDto
    {
        [Required]
        public int EvcilHayvanId { get; set; }
        [Required]
        public int VeterinerId { get; set; }
        [Required]
        public int HizmetId { get; set; }
        [Required]
        public DateTime RandevuTarihi { get; set; }
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string VeterinerAdi { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public string TarihSaat { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
    }

    public class RandevuIslemSonuc
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public RandevuDto? Randevu { get; set; }
    }
}
