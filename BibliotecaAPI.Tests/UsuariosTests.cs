using System.Net;
using System.Net.Http.Json;
using BibliotecaAPI.Models;
using BibliotecaAPI.Tests.Infraestructura;

namespace BibliotecaAPI.Tests;

[Collection("Api")]
public class UsuariosTests : ApiTestBase
{
    public UsuariosTests(BibliotecaApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Post_UsuarioValido_DevuelveCreatedYSePuedeConsultar()
    {
        var creado = await CrearUsuarioAsync("Lucia");

        var usuario = await Client.GetFromJsonAsync<Usuario>($"/api/usuarios/{creado.UsuariosId}");

        Assert.Equal("Lucia", usuario!.Nombre);
        Assert.Equal("lucia@example.com", usuario.Email);
    }

    [Fact]
    public async Task Put_UsuarioExistente_LoActualiza()
    {
        var usuario = await CrearUsuarioAsync("Pedro");
        usuario.Telefono = "611222333";

        var respuesta = await Client.PutAsJsonAsync($"/api/usuarios/{usuario.UsuariosId}", usuario);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var actualizado = await Client.GetFromJsonAsync<Usuario>($"/api/usuarios/{usuario.UsuariosId}");
        Assert.Equal("611222333", actualizado!.Telefono);
    }

    [Fact]
    public async Task Delete_UsuarioExistente_BorraElUsuario()
    {
        var usuario = await CrearUsuarioAsync();

        var respuesta = await Client.DeleteAsync($"/api/usuarios/{usuario.UsuariosId}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var despues = await Client.GetAsync($"/api/usuarios/{usuario.UsuariosId}");
        Assert.Equal(HttpStatusCode.NotFound, despues.StatusCode);
    }

    /// <summary>
    /// Test de regresión: DeleteUsuario borraba por error el LIBRO con ese id.
    /// Se crea un libro y un usuario con el mismo id para detectarlo si el bug vuelve.
    /// </summary>
    [Fact]
    public async Task Delete_Usuario_NoBorraElLibroConElMismoId()
    {
        // Arrange: crear libros y usuarios hasta que coincidan en id
        var usuario = await CrearUsuarioAsync();
        var libro = await CrearLibroAsync();
        while (libro.LibrosId < usuario.UsuariosId)
        {
            libro = await CrearLibroAsync();
        }
        while (usuario.UsuariosId < libro.LibrosId)
        {
            usuario = await CrearUsuarioAsync();
        }

        // Act
        await Client.DeleteAsync($"/api/usuarios/{usuario.UsuariosId}");

        // Assert: el libro con el mismo id sigue existiendo
        var respuestaLibro = await Client.GetAsync($"/api/libros/{libro.LibrosId}");
        Assert.Equal(HttpStatusCode.OK, respuestaLibro.StatusCode);
    }
}
