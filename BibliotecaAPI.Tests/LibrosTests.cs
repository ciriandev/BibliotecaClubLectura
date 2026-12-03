using System.Net;
using System.Net.Http.Json;
using BibliotecaAPI.Models;
using BibliotecaAPI.Tests.Infraestructura;

namespace BibliotecaAPI.Tests;

[Collection("Api")]
public class LibrosTests : ApiTestBase
{
    public LibrosTests(BibliotecaApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Post_LibroValido_DevuelveCreatedYSePuedeConsultar()
    {
        // Arrange + Act: crear el libro
        var creado = await CrearLibroAsync("El nombre del viento");

        // Act: consultarlo por su id
        var respuesta = await Client.GetAsync($"/api/libros/{creado.LibrosId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var libro = await respuesta.Content.ReadFromJsonAsync<Libro>();
        Assert.Equal("El nombre del viento", libro!.Titulo);
        Assert.Equal(3, libro.Cantidad);
    }

    [Fact]
    public async Task GetTodos_IncluyeElLibroCreado()
    {
        var creado = await CrearLibroAsync("Rayuela");

        var libros = await Client.GetFromJsonAsync<List<Libro>>("/api/libros");

        Assert.Contains(libros!, l => l.LibrosId == creado.LibrosId && l.Titulo == "Rayuela");
    }

    [Fact]
    public async Task Get_LibroInexistente_DevuelveNotFound()
    {
        var respuesta = await Client.GetAsync("/api/libros/999999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Post_LibroSinTitulo_DevuelveBadRequest()
    {
        // Falta "titulo", que es obligatorio (required) en el modelo Libro
        var respuesta = await Client.PostAsJsonAsync("/api/libros", new
        {
            autor = "Anónimo",
            isbn = "000",
            cantidad = 1
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Put_LibroExistente_LoActualiza()
    {
        var libro = await CrearLibroAsync("Título provisional");
        libro.Titulo = "Título definitivo";
        libro.Cantidad = 10;

        var respuesta = await Client.PutAsJsonAsync($"/api/libros/{libro.LibrosId}", libro);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var actualizado = await Client.GetFromJsonAsync<Libro>($"/api/libros/{libro.LibrosId}");
        Assert.Equal("Título definitivo", actualizado!.Titulo);
        Assert.Equal(10, actualizado.Cantidad);
    }

    [Fact]
    public async Task Put_IdDeLaRutaDistintoDelCuerpo_DevuelveBadRequest()
    {
        var libro = await CrearLibroAsync();

        var respuesta = await Client.PutAsJsonAsync($"/api/libros/{libro.LibrosId + 1}", libro);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Delete_LibroExistente_LoBorra()
    {
        var libro = await CrearLibroAsync();

        var respuesta = await Client.DeleteAsync($"/api/libros/{libro.LibrosId}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var despues = await Client.GetAsync($"/api/libros/{libro.LibrosId}");
        Assert.Equal(HttpStatusCode.NotFound, despues.StatusCode);
    }

    [Fact]
    public async Task Delete_LibroInexistente_DevuelveNotFound()
    {
        var respuesta = await Client.DeleteAsync("/api/libros/999999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
