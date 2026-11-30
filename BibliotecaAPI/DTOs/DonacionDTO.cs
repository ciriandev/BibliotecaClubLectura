using System.ComponentModel.DataAnnotations;

namespace BibliotecaAPI.DTOs
{
    public class DonacionDTO
    {
        [Range(1, int.MaxValue)]
        public int LibrosId { get; set; }

        [Required, StringLength(255)]
        public string Donante { get; set; } = string.Empty;

        public DateTime FechaDonacion { get; set; }

        [Range(1, int.MaxValue)]
        public int CantidadDonada { get; set; }
    }
}
