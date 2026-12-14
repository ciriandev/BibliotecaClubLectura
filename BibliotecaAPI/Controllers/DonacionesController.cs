using BibliotecaAPI.Data;
using BibliotecaAPI.DTOs;
using BibliotecaAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DonacionesController : ControllerBase
    {
        private readonly BibliotecaContext _context;

        public DonacionesController(BibliotecaContext context)
        {
            _context = context;
        }

        // GET: api/donaciones
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Donacion>>> GetDonaciones()
        {
            return await _context.Donaciones.AsNoTracking().ToListAsync();
        }

        // GET: api/donaciones/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Donacion>> GetDonacion(int id)
        {
            var donacion = await _context.Donaciones.FindAsync(id);

            if (donacion == null)
            {
                return NotFound();
            }

            return donacion;
        }

        // POST: api/donaciones
        [HttpPost]
        public async Task<ActionResult<Donacion>> PostDonacion(DonacionDTO dto)
        {
            if (!await _context.Libros.AnyAsync(l => l.LibrosId == dto.LibrosId))
            {
                return BadRequest($"No existe el libro con id {dto.LibrosId}.");
            }

            var donacion = new Donacion
            {
                LibrosId = dto.LibrosId,
                Donante = dto.Donante,
                FechaDonacion = dto.FechaDonacion,
                CantidadDonada = dto.CantidadDonada
            };

            var libro = await _context.Libros.FindAsync(dto.LibrosId);
            libro!.Cantidad += dto.CantidadDonada;

            _context.Donaciones.Add(donacion);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDonacion), new { id = donacion.DonacionesId }, donacion);
        }

        // PUT: api/donaciones/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> PutDonacion(int id, DonacionDTO dto)
        {
            var donacion = await _context.Donaciones.FindAsync(id);
            if (donacion == null)
            {
                return NotFound();
            }

            if (!await _context.Libros.AnyAsync(l => l.LibrosId == dto.LibrosId))
            {
                return BadRequest($"No existe el libro con id {dto.LibrosId}.");
            }

            var libroAnterior = await _context.Libros.FindAsync(donacion.LibrosId);
            libroAnterior!.Cantidad -= donacion.CantidadDonada;
            var libroNuevo = await _context.Libros.FindAsync(dto.LibrosId);
            libroNuevo!.Cantidad += dto.CantidadDonada;

            var prestadosAnterior = await _context.Prestados
                .CountAsync(p => p.LibrosId == libroAnterior.LibrosId && p.Estado.ToLower() != "devuelto");
            if (libroAnterior.Cantidad < prestadosAnterior)
            {
                return Conflict($"«{libroAnterior.Titulo}» se quedaría con menos ejemplares que préstamos activos.");
            }

            donacion.LibrosId = dto.LibrosId;
            donacion.Donante = dto.Donante;
            donacion.FechaDonacion = dto.FechaDonacion;
            donacion.CantidadDonada = dto.CantidadDonada;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/donaciones/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDonacion(int id)
        {
            var donacion = await _context.Donaciones.FindAsync(id);
            if (donacion == null)
            {
                return NotFound();
            }

            var libro = await _context.Libros.FindAsync(donacion.LibrosId);
            libro!.Cantidad -= donacion.CantidadDonada;
            var prestados = await _context.Prestados
                .CountAsync(p => p.LibrosId == libro.LibrosId && p.Estado.ToLower() != "devuelto");
            if (libro.Cantidad < prestados)
            {
                return Conflict($"«{libro.Titulo}» se quedaría con menos ejemplares que préstamos activos.");
            }

            _context.Donaciones.Remove(donacion);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
