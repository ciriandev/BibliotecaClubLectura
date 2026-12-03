using System.Net;
using System.Net.Http.Json;
using BibliotecaAPI.Models;
using BibliotecaAPI.Tests.Infraestructura;

namespace BibliotecaAPI.Tests;

[Collection("Api")]
public class DonacionesTests : ApiTestBase
{
    public DonacionesTests(BibliotecaApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Post_DonacionValida_DevuelveCreatedYSePuedeConsultar()
    {
        var libro = await CrearLibroAsync();

        var respuesta = await Client.PostAsJsonAsync("/api/donaciones", new
        {
            librosId = libro.LibrosId,
            donante = "Biblioteca municipal",
            fechaDonacion = new DateTime(2025, 2, 10),
            cantidadDonada = 2
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creada = await respuesta.Content.ReadFromJsonAsync<Donacion>();
        var donacion = await Client.GetFromJsonAsync<Donacion>($"/api/donaciones/{creada!.DonacionesId}");
        Assert.Equal("Biblioteca municipal", donacion!.Donante);
        Assert.Equal(2, donacion.CantidadDonada);
    }

    [Fact]
    public async Task Post_DonacionDeLibroInexistente_DevuelveBadRequest()
    {
        var respuesta = await Client.PostAsJsonAsync("/api/donaciones", new
        {
            librosId = 999999,
            donante = "Alguien",
            fechaDonacion = DateTime.Today,
            cantidadDonada = 1
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("No existe el libro", await respuesta.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("", 1)]       // donante vacío
    [InlineData("Alguien", 0)] // cantidad no positiva
    public async Task Post_DatosNoValidos_DevuelveBadRequest(string donante, int cantidadDonada)
    {
        var libro = await CrearLibroAsync();

        var respuesta = await Client.PostAsJsonAsync("/api/donaciones", new
        {
            librosId = libro.LibrosId,
            donante,
            fechaDonacion = DateTime.Today,
            cantidadDonada
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Delete_DonacionExistente_LaBorra()
    {
        var libro = await CrearLibroAsync();
        var creada = await (await Client.PostAsJsonAsync("/api/donaciones", new
        {
            librosId = libro.LibrosId,
            donante = "Club de lectura",
            fechaDonacion = DateTime.Today,
            cantidadDonada = 1
        })).Content.ReadFromJsonAsync<Donacion>();

        var respuesta = await Client.DeleteAsync($"/api/donaciones/{creada!.DonacionesId}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var despues = await Client.GetAsync($"/api/donaciones/{creada.DonacionesId}");
        Assert.Equal(HttpStatusCode.NotFound, despues.StatusCode);
    }
}
