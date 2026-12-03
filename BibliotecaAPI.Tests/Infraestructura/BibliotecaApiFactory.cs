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
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Sustituye la cadena de conexión que lee Program.cs por la de la base de datos de pruebas
        builder.UseSetting("ConnectionStrings:BibliotecaDatabase", _cadenaConexion);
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
