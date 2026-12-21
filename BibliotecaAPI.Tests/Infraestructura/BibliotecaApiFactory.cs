using System.Net.Http.Json;
using BibliotecaAPI.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace BibliotecaAPI.Tests.Infraestructura;

/// <summary>
/// Arranca la API completa en memoria para los tests, conectada a una base de datos
/// MySQL temporal con un nombre único que se borra al terminar.
/// </summary>
/// <remarks>
/// La conexión al servidor se lee de la variable de entorno BIBLIOTECA_TEST_MYSQL, sin base de datos:
///   server=localhost;user=root;password=...
/// Así las credenciales nunca se guardan en el repositorio.
/// </remarks>
public class BibliotecaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string VariableConexion = "BIBLIOTECA_TEST_MYSQL";

    private readonly string _cadenaConexion;

    // Clave de firma aleatoria en cada ejecución: los tokens de los tests no valen fuera de ellos
    private readonly string _claveJwt = Convert.ToBase64String(Guid.NewGuid().ToByteArray()) + Guid.NewGuid();

    // El login se hace una sola vez y todos los tests reutilizan el mismo token
    private readonly Lazy<Task<string>> _token;

    public BibliotecaApiFactory()
    {
        var servidor = Environment.GetEnvironmentVariable(VariableConexion);
        if (string.IsNullOrWhiteSpace(servidor))
        {
            throw new InvalidOperationException(
                $"Falta la variable de entorno {VariableConexion} con la conexión a MySQL para los tests, " +
                "por ejemplo: server=localhost;user=root;password=TU_CONTRASEÑA");
        }

        // Una base de datos distinta en cada ejecución: los tests nunca tocan datos reales.
        // Nombre corto a propósito: EF Core crea un bloqueo "__<base de datos>_EFMigrationsLock"
        // al migrar, y MySQL no admite nombres de bloqueo de más de 64 caracteres.
        var baseDeDatos = $"bib_test_{Guid.NewGuid().ToString("N")[..12]}";
        _cadenaConexion = $"{servidor.TrimEnd(';')};database={baseDeDatos}";
        _token = new Lazy<Task<string>>(IniciarSesionAsync);
    }

    /// <summary>Token de una cuenta de pruebas, para enviarlo como "Authorization: Bearer ...".</summary>
    public Task<string> ObtenerTokenAsync() => _token.Value;

    private async Task<string> IniciarSesionAsync()
    {
        var cliente = CreateClient();
        var credenciales = new { email = "tests@example.com", password = "ClaveDeLosTests123!" };

        var registro = await cliente.PostAsJsonAsync("/api/auth/registro", credenciales);
        registro.EnsureSuccessStatusCode();

        var login = await cliente.PostAsJsonAsync("/api/auth/login", credenciales);
        login.EnsureSuccessStatusCode();
        var respuesta = await login.Content.ReadFromJsonAsync<RespuestaLogin>();
        return respuesta!.Token;
    }

    private record RespuestaLogin(string Token, DateTime ExpiraEn);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Sustituye la cadena de conexión que lee Program.cs por la de la base de datos de pruebas
        builder.UseSetting("ConnectionStrings:BibliotecaDatabase", _cadenaConexion);
        builder.UseSetting("Jwt:Key", _claveJwt);
        builder.UseEnvironment("Development");
    }

    // xUnit llama a este método antes del primer test: arrancar la API aplica las migraciones
    public Task InitializeAsync()
    {
        _ = Server;
        return Task.CompletedTask;
    }

    // ...y a este al terminar todos los tests: borra la base de datos temporal
    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BibliotecaContext>();
            await db.Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }
}
