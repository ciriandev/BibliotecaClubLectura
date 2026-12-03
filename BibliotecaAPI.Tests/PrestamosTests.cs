using System.Net;
using System.Net.Http.Json;
using BibliotecaAPI.Models;
using BibliotecaAPI.Tests.Infraestructura;

namespace BibliotecaAPI.Tests;

[Collection("Api")]
public class PrestamosTests : ApiTestBase
{
    public PrestamosTests(BibliotecaApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Post_PrestamoValido_DevuelveCreatedConLibroYUsuario()
    {
        // Arrange
        var libro = await CrearLibroAsync("La sombra del viento");
        var usuario = await CrearUsuarioAsync("Marta");

        // Act
        var respuesta = await Client.PostAsJsonAsync("/api/prestamos", new
        {
            librosId = libro.LibrosId,
            usuariosId = usuario.UsuariosId,
            fechaPrestamo = new DateTime(2025, 1, 15),
            estado = "Prestado"
        });

        // Assert: se crea y, al consultarlo, trae el libro y el usuario incluidos
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creado = await respuesta.Content.ReadFromJsonAsync<Prestado>();

        var prestamo = await Client.GetFromJsonAsync<Prestado>($"/api/prestamos/{creado!.PrestadosId}");
        Assert.Equal("La sombra del viento", prestamo!.Libro?.Titulo);
        Assert.Equal("Marta", prestamo.Usuario?.Nombre);
        Assert.Null(prestamo.FechaDevolucion);
    }

    [Fact]
    public async Task Post_PrestamoConLibroInexistente_DevuelveBadRequestConMensaje()
    {
        var usuario = await CrearUsuarioAsync();

        var respuesta = await Client.PostAsJsonAsync("/api/prestamos", new
        {
            librosId = 999999,
            usuariosId = usuario.UsuariosId,
            fechaPrestamo = DateTime.Today,
            estado = "Prestado"
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("No existe el libro", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_PrestamoConUsuarioInexistente_DevuelveBadRequestConMensaje()
    {
        var libro = await CrearLibroAsync();

        var respuesta = await Client.PostAsJsonAsync("/api/prestamos", new
        {
            librosId = libro.LibrosId,
            usuariosId = 999999,
            fechaPrestamo = DateTime.Today,
            estado = "Prestado"
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("No existe el usuario", await respuesta.Content.ReadAsStringAsync());
    }

    // Un mismo test ejecutado con varios datos de entrada no válidos (validación del DTO)
    [Theory]
    [InlineData(0, 1, "Prestado")]   // librosId fuera de rango
    [InlineData(1, 0, "Prestado")]   // usuariosId fuera de rango
    [InlineData(1, 1, "")]           // estado vacío
    public async Task Post_DatosNoValidos_DevuelveBadRequest(int librosId, int usuariosId, string estado)
    {
        var respuesta = await Client.PostAsJsonAsync("/api/prestamos", new
        {
            librosId,
            usuariosId,
            fechaPrestamo = DateTime.Today,
            estado
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Put_RegistrarDevolucion_ActualizaEstadoYFecha()
    {
        var libro = await CrearLibroAsync();
        var usuario = await CrearUsuarioAsync();
        var creado = await (await Client.PostAsJsonAsync("/api/prestamos", new
        {
            librosId = libro.LibrosId,
            usuariosId = usuario.UsuariosId,
            fechaPrestamo = new DateTime(2025, 3, 1),
            estado = "Prestado"
        })).Content.ReadFromJsonAsync<Prestado>();

        var respuesta = await Client.PutAsJsonAsync($"/api/prestamos/{creado!.PrestadosId}", new
        {
            librosId = libro.LibrosId,
            usuariosId = usuario.UsuariosId,
            fechaPrestamo = new DateTime(2025, 3, 1),
            fechaDevolucion = new DateTime(2025, 3, 20),
            estado = "Devuelto"
        });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var prestamo = await Client.GetFromJsonAsync<Prestado>($"/api/prestamos/{creado.PrestadosId}");
        Assert.Equal("Devuelto", prestamo!.Estado);
        Assert.Equal(new DateTime(2025, 3, 20), prestamo.FechaDevolucion);
    }

    [Fact]
    public async Task Put_PrestamoInexistente_DevuelveNotFound()
    {
        var respuesta = await Client.PutAsJsonAsync("/api/prestamos/999999", new
        {
            librosId = 1,
            usuariosId = 1,
            fechaPrestamo = DateTime.Today,
            estado = "Prestado"
        });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
