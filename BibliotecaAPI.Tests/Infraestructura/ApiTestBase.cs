using System.Net;
using System.Net.Http.Json;
using BibliotecaAPI.Models;

namespace BibliotecaAPI.Tests.Infraestructura;

/// <summary>
/// Clase base de los tests: da un HttpClient conectado a la API en memoria
/// y métodos para crear datos de prueba en una línea.
/// Cada clase hija debe llevar [Collection("Api")] para compartir la API (xUnit no hereda ese atributo).
/// </summary>
public abstract class ApiTestBase
{
    protected readonly HttpClient Client;

    protected ApiTestBase(BibliotecaApiFactory factory)
    {
        Client = factory.CreateClient();
    }

    protected async Task<Libro> CrearLibroAsync(string titulo = "Cien años de soledad", int cantidad = 3)
    {
        var respuesta = await Client.PostAsJsonAsync("/api/libros", new
        {
            titulo,
            autor = "Gabriel García Márquez",
            isbn = "978-8497592208",
            cantidad
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<Libro>())!;
    }

    protected async Task<Usuario> CrearUsuarioAsync(string nombre = "Ana")
    {
        var respuesta = await Client.PostAsJsonAsync("/api/usuarios", new
        {
            nombre,
            apellido = "García",
            email = $"{nombre.ToLowerInvariant()}@example.com",
            telefono = "600000000"
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<Usuario>())!;
    }
}
