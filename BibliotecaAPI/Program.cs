using BibliotecaAPI.Data;
using BibliotecaAPI.Services;
using Microsoft.EntityFrameworkCore;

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

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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

app.UseAuthorization();
app.MapControllers();

app.Run();

// Hace visible la clase Program al proyecto de tests (WebApplicationFactory<Program>)
public partial class Program { }
