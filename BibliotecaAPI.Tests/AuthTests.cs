using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BibliotecaAPI.Data;
using BibliotecaAPI.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BibliotecaAPI.Tests;

/// <summary>
/// Autenticación con JWT: registro, login y qué endpoints exigen token.
/// Usa un cliente SIN token (<see cref="Anonimo"/>) para comprobar lo que ve
/// alguien que no ha iniciado sesión.
/// </summary>
[Collection("Api")]
public class AuthTests : ApiTestBase
{
    private const string Password = "Secreta123!";

    private readonly BibliotecaApiFactory _factory;
    private readonly HttpClient Anonimo;

    public AuthTests(BibliotecaApiFactory factory) : base(factory)
    {
        _factory = factory;
        Anonimo = factory.CreateClient();
    }

    private record RespuestaLogin(string Token, DateTime ExpiraEn);

    // Un email distinto en cada test para que no choquen entre sí
    private static string EmailNuevo() => $"socio_{Guid.NewGuid():N}@example.com";

    private Task<HttpResponseMessage> RegistrarAsync(string email, string password = Password) =>
        Anonimo.PostAsJsonAsync("/api/auth/registro", new { email, password });

    private Task<HttpResponseMessage> LoginAsync(string email, string password = Password) =>
        Anonimo.PostAsJsonAsync("/api/auth/login", new { email, password });

    // ---------- Registro ----------

    [Fact]
    public async Task Registro_DatosValidos_DevuelveCreatedSinLaPassword()
    {
        var respuesta = await RegistrarAsync(EmailNuevo());

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Password, cuerpo);
        Assert.DoesNotContain("password", cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Registro_EmailRepetido_DevuelveConflict()
    {
        var email = EmailNuevo();
        await RegistrarAsync(email);

        var respuesta = await RegistrarAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("no-es-un-email", Password)]
    [InlineData("valido@example.com", "corta")]
    public async Task Registro_DatosInvalidos_DevuelveBadRequest(string email, string password)
    {
        var respuesta = await RegistrarAsync(email, password);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Registro_GuardaLaPasswordCifrada()
    {
        var email = EmailNuevo();
        await RegistrarAsync(email);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BibliotecaContext>();
        var hash = await db.Database
            .SqlQuery<string>($"SELECT PasswordHash AS Value FROM Cuentas WHERE Email = {email}")
            .SingleAsync();

        Assert.NotEqual(Password, hash);
        Assert.DoesNotContain(Password, hash);
    }

    // ---------- Login ----------

    [Fact]
    public async Task Login_CredencialesCorrectas_DevuelveUnToken()
    {
        var email = EmailNuevo();
        await RegistrarAsync(email);

        var respuesta = await LoginAsync(email);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var token = await respuesta.Content.ReadFromJsonAsync<RespuestaLogin>();
        Assert.Equal(3, token!.Token.Split('.').Length); // cabecera.datos.firma
        Assert.True(token.ExpiraEn > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_PasswordIncorrecta_DevuelveUnauthorized()
    {
        var email = EmailNuevo();
        await RegistrarAsync(email);

        var respuesta = await LoginAsync(email, "OtraClave999!");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_EmailInexistente_DevuelveUnauthorized()
    {
        var respuesta = await LoginAsync(EmailNuevo());

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    // ---------- Qué está protegido ----------

    [Theory]
    [InlineData("/api/libros")]
    [InlineData("/api/libros/1/disponibilidad")]
    public async Task SinToken_ElCatalogoEsPublico(string url)
    {
        await CrearLibroAsync();

        var respuesta = await Anonimo.GetAsync(url);

        Assert.NotEqual(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("/api/usuarios")]
    [InlineData("/api/prestamos")]
    [InlineData("/api/donaciones")]
    public async Task SinToken_LosDatosPersonalesNoSeVen(string url)
    {
        var respuesta = await Anonimo.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task SinToken_NoSePuedeCrearUnLibro()
    {
        var respuesta = await Anonimo.PostAsJsonAsync("/api/libros", new
        {
            titulo = "Pirata", autor = "Anónimo", isbn = "000", cantidad = 1
        });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task TokenFalso_DevuelveUnauthorized()
    {
        var falso = new HttpRequestMessage(HttpMethod.Get, "/api/usuarios");
        falso.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "esto.no.vale");

        var respuesta = await Anonimo.SendAsync(falso);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task ConToken_SePuedenVerLosUsuarios()
    {
        var email = EmailNuevo();
        await RegistrarAsync(email);
        var token = await (await LoginAsync(email)).Content.ReadFromJsonAsync<RespuestaLogin>();

        var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/usuarios");
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token!.Token);
        var respuesta = await Anonimo.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }
}
