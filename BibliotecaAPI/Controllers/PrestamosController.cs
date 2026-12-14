using BibliotecaAPI.Data;
using BibliotecaAPI.DTOs;
using BibliotecaAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PrestamosController : ControllerBase
    {
        private readonly BibliotecaContext _context;

        public PrestamosController(BibliotecaContext context)
        {
            _context = context;
        }

        // GET: api/prestamos
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Prestado>>> GetPrestamos()
        {
            return await _context.Prestados
                .Include(p => p.Libro)
                .Include(p => p.Usuario)
                .AsNoTracking()
                .ToListAsync();
        }

        // GET: api/prestamos/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Prestado>> GetPrestamo(int id)
        {
            var prestamo = await _context.Prestados
                .Include(p => p.Libro)
                .Include(p => p.Usuario)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PrestadosId == id);

            if (prestamo == null)
            {
                return NotFound();
            }

            return prestamo;
        }

        // POST: api/prestamos
        [HttpPost]
        public async Task<ActionResult<Prestado>> PostPrestamo(PrestamoDTO dto)
        {
            var error = await ValidarReferencias(dto);
            if (error != null)
            {
                return error;
            }

            if (!string.Equals(dto.Estado, "Devuelto", StringComparison.OrdinalIgnoreCase))
            {
                var libro = await _context.Libros.FindAsync(dto.LibrosId);
                var activos = await _context.Prestados
                    .CountAsync(p => p.LibrosId == dto.LibrosId && p.Estado.ToLower() != "devuelto");
                if (activos >= libro!.Cantidad)
                {
                    return Conflict($"No quedan ejemplares disponibles de «{libro.Titulo}».");
                }
            }

            var prestamo = new Prestado
            {
                LibrosId = dto.LibrosId,
                UsuariosId = dto.UsuariosId,
                FechaPrestamo = dto.FechaPrestamo,
                FechaDevolucion = dto.FechaDevolucion,
                Estado = dto.Estado
            };

            _context.Prestados.Add(prestamo);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetPrestamo), new { id = prestamo.PrestadosId }, prestamo);
        }

        // PUT: api/prestamos/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> PutPrestamo(int id, PrestamoDTO dto)
        {
            var prestamo = await _context.Prestados.FindAsync(id);
            if (prestamo == null)
            {
                return NotFound();
            }

            var error = await ValidarReferencias(dto);
            if (error != null)
            {
                return error;
            }

            if (!string.Equals(dto.Estado, "Devuelto", StringComparison.OrdinalIgnoreCase))
            {
                var libro = await _context.Libros.FindAsync(dto.LibrosId);
                var otrosActivos = await _context.Prestados
                    .CountAsync(p => p.LibrosId == dto.LibrosId && p.PrestadosId != id && p.Estado.ToLower() != "devuelto");
                if (otrosActivos >= libro!.Cantidad)
                {
                    return Conflict($"No quedan ejemplares disponibles de «{libro.Titulo}».");
                }
            }

            prestamo.LibrosId = dto.LibrosId;
            prestamo.UsuariosId = dto.UsuariosId;
            prestamo.FechaPrestamo = dto.FechaPrestamo;
            prestamo.FechaDevolucion = dto.FechaDevolucion;
            prestamo.Estado = dto.Estado;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/prestamos/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePrestamo(int id)
        {
            var prestamo = await _context.Prestados.FindAsync(id);
            if (prestamo == null)
            {
                return NotFound();
            }

            _context.Prestados.Remove(prestamo);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private async Task<ActionResult?> ValidarReferencias(PrestamoDTO dto)
        {
            if (!await _context.Libros.AnyAsync(l => l.LibrosId == dto.LibrosId))
            {
                return BadRequest($"No existe el libro con id {dto.LibrosId}.");
            }

            if (!await _context.Usuarios.AnyAsync(u => u.UsuariosId == dto.UsuariosId))
            {
                return BadRequest($"No existe el usuario con id {dto.UsuariosId}.");
            }

            return null;
        }
    }
}
