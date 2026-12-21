using System.ComponentModel.DataAnnotations;

namespace BibliotecaAPI.DTOs
{
    /// <summary>Datos para crear una cuenta.</summary>
    public class RegistroDTO
    {
        [Required, EmailAddress, StringLength(200)]
        public string Email { get; set; } = "";

        [Required, StringLength(100, MinimumLength = 8,
            ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        public string Password { get; set; } = "";
    }

    /// <summary>Datos para iniciar sesión.</summary>
    public class LoginDTO
    {
        [Required]
        public string Email { get; set; } = "";

        [Required]
        public string Password { get; set; } = "";
    }

    /// <summary>Cuenta creada (sin la contraseña, claro).</summary>
    public record CuentaDTO(int CuentaId, string Email);

    /// <summary>Token que hay que enviar en la cabecera Authorization: Bearer ...</summary>
    public record TokenDTO(string Token, DateTime ExpiraEn);
}
