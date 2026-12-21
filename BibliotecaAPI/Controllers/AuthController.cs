using BibliotecaAPI.Data;
using BibliotecaAPI.DTOs;
using BibliotecaAPI.Models;
using BibliotecaAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Controllers
{
    /// <summary>Registro e inicio de sesión. Es lo único, junto al catálogo, que no pide token.</summary>
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly BibliotecaContext _context;
        private readonly TokenService _tokens;
        private readonly IPasswordHasher<Cuenta> _hasher;

        public AuthController(BibliotecaContext context, TokenService tokens, IPasswordHasher<Cuenta> hasher)
        {
            _context = context;
            _tokens = tokens;
            _hasher = hasher;
        }

        // POST: api/auth/registro
        [HttpPost("registro")]
        public async Task<ActionResult<CuentaDTO>> Registro(RegistroDTO dto)
        {
            var email = NormalizarEmail(dto.Email);
            if (await _context.Cuentas.AnyAsync(c => c.Email == email))
            {
                return Conflict("Ya existe una cuenta con ese email.");
            }

            var cuenta = new Cuenta { Email = email, PasswordHash = "" };
            // El hash incluye una "sal" aleatoria: dos cuentas con la misma contraseña
            // tienen hashes distintos, y no se puede volver atrás para obtener la contraseña.
            cuenta.PasswordHash = _hasher.HashPassword(cuenta, dto.Password);

            _context.Cuentas.Add(cuenta);
            await _context.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new CuentaDTO(cuenta.CuentaId, cuenta.Email));
        }

        // POST: api/auth/login
        [HttpPost("login")]
        public async Task<ActionResult<TokenDTO>> Login(LoginDTO dto)
        {
            var email = NormalizarEmail(dto.Email);
            var cuenta = await _context.Cuentas.SingleOrDefaultAsync(c => c.Email == email);

            // Mismo mensaje si no existe el email o si falla la contraseña:
            // así no se da pistas sobre qué emails están registrados.
            if (cuenta == null ||
                _hasher.VerifyHashedPassword(cuenta, cuenta.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Email o contraseña incorrectos.");
            }

            return _tokens.CrearToken(cuenta);
        }

        // "Ana@Example.com " y "ana@example.com" son la misma cuenta
        private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
    }
}
