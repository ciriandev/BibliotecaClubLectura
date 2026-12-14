using System.Net;
using System.Net.Http.Json;
using BibliotecaAPI.Models;
using BibliotecaAPI.Tests.Infraestructura;

namespace BibliotecaAPI.Tests;

/// <summary>
/// Reglas de stock (escritas antes que el código, con TDD):
/// - Disponibles = Cantidad del libro - préstamos activos (estado distinto de "Devuelto").
/// - No se puede prestar un libro sin ejemplares disponibles (409 Conflict).
/// - Devolver un préstamo libera el ejemplar.
/// - Las donaciones suman ejemplares; borrarlas o editarlas los recalcula, sin quedar por debajo de lo prestado.
/// </summary>
[Collection("Api")]
public class StockTests : ApiTestBase
{
    // Forma de la respuesta de GET /api/libros/{id}/disponibilidad
    private record Disponibilidad(int LibrosId, int Total, int Prestados, int Disponibles);

    public StockTests(BibliotecaApiFactory factory) : base(factory) { }

    // ---------- Regla 1: consultar la disponibilidad ----------

    [Fact]
    public async Task Disponibilidad_LibroSinPrestamos_TodosLosEjemplaresDisponibles()
    {
        var libro = await CrearLibroAsync(cantidad: 3);

        var disponibilidad = await ConsultarDisponibilidadAsync(libro.LibrosId);

        Assert.Equal(new Disponibilidad(libro.LibrosId, Total: 3, Prestados: 0, Disponibles: 3), disponibilidad);
    }

    [Fact]
    public async Task Disponibilidad_LibroInexistente_DevuelveNotFound()
    {
        var respuesta = await Client.GetAsync("/api/libros/999999/disponibilidad");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    // ---------- Regla 2: un préstamo activo ocupa un ejemplar ----------

    [Fact]
    public async Task Prestamo_Activo_DescuentaUnEjemplarDisponible()
    {
        var libro = await CrearLibroAsync(cantidad: 2);

        await PrestarAsync(libro.LibrosId);

        var disponibilidad = await ConsultarDisponibilidadAsync(libro.LibrosId);
        Assert.Equal(1, disponibilidad.Prestados);
        Assert.Equal(1, disponibilidad.Disponibles);
    }

    [Fact]
    public async Task Prestamo_SinEjemplaresDisponibles_DevuelveConflict()
    {
        var libro = await CrearLibroAsync("El Quijote", cantidad: 1);
        await PrestarAsync(libro.LibrosId);

        var respuesta = await EnviarPrestamoAsync(libro.LibrosId);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Contains("No quedan ejemplares", await respuesta.Content.ReadAsStringAsync());
    }

    // ---------- Regla 3: devolver libera el ejemplar ----------

    [Fact]
    public async Task Devolver_Prestamo_LiberaElEjemplar()
    {
        var libro = await CrearLibroAsync(cantidad: 1);
        var prestamo = await PrestarAsync(libro.LibrosId);

        await ActualizarPrestamoAsync(prestamo, estado: "Devuelto", fechaDevolucion: DateTime.Today);

        Assert.Equal(1, (await ConsultarDisponibilidadAsync(libro.LibrosId)).Disponibles);
        var otroPrestamo = await EnviarPrestamoAsync(libro.LibrosId);
        Assert.Equal(HttpStatusCode.Created, otroPrestamo.StatusCode);
    }

    [Fact]
    public async Task Reactivar_PrestamoDevuelto_SinEjemplares_DevuelveConflict()
    {
        var libro = await CrearLibroAsync(cantidad: 1);
        await PrestarAsync(libro.LibrosId);
        // Un préstamo ya devuelto no ocupa ejemplar, así que se puede registrar aunque no quede stock
        var devuelto = await PrestarAsync(libro.LibrosId, estado: "Devuelto");

        var respuesta = await ActualizarPrestamoAsync(devuelto, estado: "Prestado", fechaDevolucion: null);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Editar_PrestamoActivo_NoSeCuentaDosVeces()
    {
        // Con un único ejemplar prestado, editar ese mismo préstamo no debe dar "sin stock"
        var libro = await CrearLibroAsync(cantidad: 1);
        var prestamo = await PrestarAsync(libro.LibrosId);

        var respuesta = await ActualizarPrestamoAsync(prestamo, estado: "Prestado", fechaDevolucion: null);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
    }

    // ---------- Regla 4: las donaciones suman ejemplares ----------

    [Fact]
    public async Task Donacion_SumaEjemplaresAlLibro()
    {
        var libro = await CrearLibroAsync(cantidad: 2);

        await DonarAsync(libro.LibrosId, cantidad: 3);

        Assert.Equal(5, await CantidadDelLibroAsync(libro.LibrosId));
        Assert.Equal(5, (await ConsultarDisponibilidadAsync(libro.LibrosId)).Disponibles);
    }

    [Fact]
    public async Task BorrarDonacion_RestaLosEjemplaresDonados()
    {
        var libro = await CrearLibroAsync(cantidad: 2);
        var donacion = await DonarAsync(libro.LibrosId, cantidad: 3);

        var respuesta = await Client.DeleteAsync($"/api/donaciones/{donacion.DonacionesId}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(2, await CantidadDelLibroAsync(libro.LibrosId));
    }

    [Fact]
    public async Task BorrarDonacion_DejariaMenosEjemplaresQuePrestados_DevuelveConflict()
    {
        // El único ejemplar del libro viene de una donación y está prestado
        var libro = await CrearLibroAsync(cantidad: 0);
        var donacion = await DonarAsync(libro.LibrosId, cantidad: 1);
        await PrestarAsync(libro.LibrosId);

        var respuesta = await Client.DeleteAsync($"/api/donaciones/{donacion.DonacionesId}");

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal(1, await CantidadDelLibroAsync(libro.LibrosId));
    }

    [Fact]
    public async Task EditarDonacion_AjustaLaDiferenciaDeEjemplares()
    {
        var libro = await CrearLibroAsync(cantidad: 2);
        var donacion = await DonarAsync(libro.LibrosId, cantidad: 3);   // 2 + 3 = 5

        var respuesta = await Client.PutAsJsonAsync($"/api/donaciones/{donacion.DonacionesId}", new
        {
            librosId = libro.LibrosId,
            donante = donacion.Donante,
            fechaDonacion = donacion.FechaDonacion,
            cantidadDonada = 1                                         // 2 + 1 = 3
        });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(3, await CantidadDelLibroAsync(libro.LibrosId));
    }

    // ---------- Utilidades ----------

    private async Task<Disponibilidad> ConsultarDisponibilidadAsync(int librosId)
    {
        var respuesta = await Client.GetAsync($"/api/libros/{librosId}/disponibilidad");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<Disponibilidad>())!;
    }

    private async Task<HttpResponseMessage> EnviarPrestamoAsync(int librosId, string estado = "Prestado")
    {
        var usuario = await CrearUsuarioAsync();
        return await Client.PostAsJsonAsync("/api/prestamos", new
        {
            librosId,
            usuariosId = usuario.UsuariosId,
            fechaPrestamo = DateTime.Today,
            estado
        });
    }

    private async Task<Prestado> PrestarAsync(int librosId, string estado = "Prestado")
    {
        var respuesta = await EnviarPrestamoAsync(librosId, estado);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<Prestado>())!;
    }

    private Task<HttpResponseMessage> ActualizarPrestamoAsync(Prestado prestamo, string estado, DateTime? fechaDevolucion) =>
        Client.PutAsJsonAsync($"/api/prestamos/{prestamo.PrestadosId}", new
        {
            librosId = prestamo.LibrosId,
            usuariosId = prestamo.UsuariosId,
            fechaPrestamo = prestamo.FechaPrestamo,
            fechaDevolucion,
            estado
        });

    private async Task<Donacion> DonarAsync(int librosId, int cantidad)
    {
        var respuesta = await Client.PostAsJsonAsync("/api/donaciones", new
        {
            librosId,
            donante = "Socio del club",
            fechaDonacion = DateTime.Today,
            cantidadDonada = cantidad
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<Donacion>())!;
    }

    private async Task<int> CantidadDelLibroAsync(int librosId) =>
        (await Client.GetFromJsonAsync<Libro>($"/api/libros/{librosId}"))!.Cantidad;
}
