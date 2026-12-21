namespace BibliotecaAPI.Models
{
    /// <summary>
    /// Cuenta para iniciar sesión en la API. Es distinta de <see cref="Usuario"/>,
    /// que representa a los socios del club que piden libros prestados.
    /// </summary>
    public class Cuenta
    {
        public int CuentaId { get; set; }

        /// <summary>Se guarda siempre en minúsculas para que no haya duplicados por mayúsculas.</summary>
        public required string Email { get; set; }

        /// <summary>Hash de la contraseña (PBKDF2). La contraseña original nunca se guarda.</summary>
        public required string PasswordHash { get; set; }
    }
}
