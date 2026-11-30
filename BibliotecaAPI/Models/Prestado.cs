namespace BibliotecaAPI.Models
{
    public class Prestado
    {
        public int PrestadosId { get; set; }  // Clave primaria
        public int LibrosId { get; set; }     // Clave foránea
        public int UsuariosId { get; set; }   // Clave foránea
        public DateTime FechaPrestamo { get; set; }
        public DateTime? FechaDevolucion { get; set; }
        public required string Estado { get; set; }

        // Relaciones (se rellenan al consultar con Include)
        public Libro? Libro { get; set; }
        public Usuario? Usuario { get; set; }
    }
}
