using System.Security.Claims;
using System.Text;
using BibliotecaAPI.DTOs;
using BibliotecaAPI.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BibliotecaAPI.Services
{
    /// <summary>Configuración de los tokens (sección "Jwt" de la configuración).</summary>
    public class JwtOptions
    {
        public const string Seccion = "Jwt";

        /// <summary>Clave secreta para firmar los tokens. NUNCA va en el repositorio.</summary>
        public string Key { get; set; } = "";
        public string Issuer { get; set; } = "BibliotecaAPI";
        public string Audience { get; set; } = "BibliotecaApp";
        public int MinutosDeValidez { get; set; } = 120;

        /// <summary>La misma clave sirve para firmar (aquí) y para comprobar la firma (en Program.cs).</summary>
        public SymmetricSecurityKey ClaveDeFirma() => new(Encoding.UTF8.GetBytes(Key));
    }

    /// <summary>Genera el JWT que se entrega al iniciar sesión.</summary>
    public class TokenService
    {
        private readonly JwtOptions _opciones;

        public TokenService(IOptions<JwtOptions> opciones)
        {
            _opciones = opciones.Value;
        }

        public TokenDTO CrearToken(Cuenta cuenta)
        {
            var expira = DateTime.UtcNow.AddMinutes(_opciones.MinutosDeValidez);

            var descriptor = new SecurityTokenDescriptor
            {
                // Los "claims" son los datos que viajan dentro del token: quién es y su email.
                // Se pueden leer (no van cifrados), pero no modificar sin romper la firma.
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, cuenta.CuentaId.ToString()),
                    new Claim(JwtRegisteredClaimNames.Email, cuenta.Email),
                }),
                Issuer = _opciones.Issuer,
                Audience = _opciones.Audience,
                Expires = expira,
                SigningCredentials = new SigningCredentials(
                    _opciones.ClaveDeFirma(), SecurityAlgorithms.HmacSha256),
            };

            var token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenDTO(token, expira);
        }
    }
}
