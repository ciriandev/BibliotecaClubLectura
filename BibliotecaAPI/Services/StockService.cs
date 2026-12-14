using BibliotecaAPI.Data;
using BibliotecaAPI.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Services
{
    /// <summary>
    /// Reglas de stock de la biblioteca, en un único sitio:
    /// - Libro.Cantidad son los ejemplares que tiene el club.
    /// - Un préstamo está activo mientras su estado no sea "Devuelto" y ocupa un ejemplar.
    /// - Disponibles = Cantidad - préstamos activos; nunca puede ser negativo.
    /// </summary>
    public class StockService
    {
        public const string EstadoDevuelto = "Devuelto";

        private readonly BibliotecaContext _context;

        public StockService(BibliotecaContext context)
        {
            _context = context;
        }

        public static bool EstaActivo(string estado) =>
            !string.Equals(estado, EstadoDevuelto, StringComparison.OrdinalIgnoreCase);

        /// <summary>Préstamos activos de un libro, sin contar opcionalmente uno (el que se está editando).</summary>
        public Task<int> ContarPrestamosActivosAsync(int librosId, int? excluirPrestamoId = null) =>
            _context.Prestados.CountAsync(p =>
                p.LibrosId == librosId &&
                p.PrestadosId != excluirPrestamoId &&
                p.Estado.ToLower() != "devuelto");

        public async Task<DisponibilidadDTO?> ObtenerDisponibilidadAsync(int librosId)
        {
            var libro = await _context.Libros.FindAsync(librosId);
            if (libro == null)
            {
                return null;
            }

            var prestados = await ContarPrestamosActivosAsync(librosId);
            return new DisponibilidadDTO(librosId, libro.Cantidad, prestados, libro.Cantidad - prestados);
        }

        /// <summary>
        /// Comprueba si se puede guardar un préstamo con ese estado sobre ese libro.
        /// Devuelve el motivo si no se puede, o null si es correcto.
        /// </summary>
        public async Task<string?> ComprobarPrestamoAsync(int librosId, string estado, int? prestamoId = null)
        {
            if (!EstaActivo(estado))
            {
                return null; // un préstamo devuelto no ocupa ejemplar
            }

            var libro = await _context.Libros.FindAsync(librosId);
            var otrosActivos = await ContarPrestamosActivosAsync(librosId, prestamoId);
            return otrosActivos >= libro!.Cantidad
                ? $"No quedan ejemplares disponibles de «{libro.Titulo}»."
                : null;
        }

        /// <summary>
        /// Suma (o resta, con un valor negativo) ejemplares a un libro sin guardar todavía.
        /// Devuelve el motivo si el libro quedaría con menos ejemplares que préstamos activos.
        /// </summary>
        public async Task<string?> AjustarEjemplaresAsync(int librosId, int diferencia)
        {
            var libro = await _context.Libros.FindAsync(librosId);
            libro!.Cantidad += diferencia;

            var prestados = await ContarPrestamosActivosAsync(librosId);
            return libro.Cantidad < prestados
                ? $"«{libro.Titulo}» se quedaría con menos ejemplares que préstamos activos."
                : null;
        }
    }
}
