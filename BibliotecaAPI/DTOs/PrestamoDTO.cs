using System.ComponentModel.DataAnnotations;

namespace BibliotecaAPI.DTOs
{
    public class PrestamoDTO
    {
        [Range(1, int.MaxValue)]
        public int LibrosId { get; set; }

        [Range(1, int.MaxValue)]
        public int UsuariosId { get; set; }

        public DateTime FechaPrestamo { get; set; }

        public DateTime? FechaDevolucion { get; set; }

        [Required, StringLength(50)]
        public string Estado { get; set; } = "Prestado";
    }
}
