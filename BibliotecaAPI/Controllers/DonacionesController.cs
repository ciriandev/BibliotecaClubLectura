using BibliotecaAPI.Data;
using BibliotecaAPI.DTOs;
using BibliotecaAPI.Models;
using BibliotecaAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DonacionesController : ControllerBase
    {
        private readonly BibliotecaContext _context;
        private readonly StockService _stock;

        public DonacionesController(BibliotecaContext context, StockService stock)
        {
            _context = context;
            _stock = stock;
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

            await _stock.AjustarEjemplaresAsync(dto.LibrosId, dto.CantidadDonada);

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

            // Se deshace la donación anterior y se aplica la nueva (puede cambiar de libro)
            await _stock.AjustarEjemplaresAsync(dto.LibrosId, dto.CantidadDonada);
            var conflicto = await _stock.AjustarEjemplaresAsync(donacion.LibrosId, -donacion.CantidadDonada);
            if (conflicto != null)
            {
                return Conflict(conflicto);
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

            var conflicto = await _stock.AjustarEjemplaresAsync(donacion.LibrosId, -donacion.CantidadDonada);
            if (conflicto != null)
            {
                return Conflict(conflicto);
            }

            _context.Donaciones.Remove(donacion);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
