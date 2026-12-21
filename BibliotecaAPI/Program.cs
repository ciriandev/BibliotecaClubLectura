using BibliotecaAPI.Data;
using BibliotecaAPI.Models;
using BibliotecaAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// La cadena de conexión NO se guarda en el repositorio.
// En local:  dotnet user-secrets set "ConnectionStrings:BibliotecaDatabase" "server=...;password=..."
// En Docker: variable de entorno ConnectionStrings__BibliotecaDatabase (ver docker-compose.yml)
var connectionString = builder.Configuration.GetConnectionString("BibliotecaDatabase");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Falta la cadena de conexión 'BibliotecaDatabase'. Configúrala con user-secrets o con la variable de entorno ConnectionStrings__BibliotecaDatabase.");
}

builder.Services.AddDbContext<BibliotecaContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0))));

// CORS abierto solo para desarrollo (permite usar la app Flutter en versión web)
builder.Services.AddCors(options =>
    options.AddPolicy("Desarrollo", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// Reglas de stock (una instancia por petición, igual que el DbContext que utiliza)
builder.Services.AddScoped<StockService>();

// ---------- Autenticación con JWT ----------
// La clave que firma los tokens tampoco va en el repositorio:
// En local:  dotnet user-secrets set "Jwt:Key" "una-clave-larga-de-al-menos-32-caracteres"
// En Docker: variable de entorno Jwt__Key (ver docker-compose.yml)
var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Falta la clave 'Jwt:Key' o tiene menos de 32 caracteres. Configúrala con user-secrets o con la variable de entorno Jwt__Key.");
}
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Seccion));
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<Cuenta>, PasswordHasher<Cuenta>>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Qué se comprueba en cada petición antes de aceptar el token
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.ClaveDeFirma(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });

// Seguro por defecto: todo endpoint exige iniciar sesión salvo los marcados con [AllowAnonymous]
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Botón "Authorize" en Swagger para pegar el token y probar los endpoints protegidos
    var esquema = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega aquí el token que devuelve POST /api/auth/login",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
    };
    c.AddSecurityDefinition("Bearer", esquema);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { [esquema] = Array.Empty<string>() });
});

var app = builder.Build();

// Crea o actualiza la base de datos al arrancar (aplica las migraciones pendientes)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BibliotecaContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseCors("Desarrollo");
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Biblioteca API v1");
        c.RoutePrefix = string.Empty; // Swagger en la raíz
    });
}
else
{
    app.UseHttpsRedirection();
}

// El orden importa: primero se identifica quién llama (token) y después se decide si puede pasar
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Hace visible la clase Program al proyecto de tests (WebApplicationFactory<Program>)
public partial class Program { }
