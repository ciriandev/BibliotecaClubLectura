# 📚 Biblioteca Club de Lectura — API REST

API REST para gestionar la biblioteca de un club de lectura: **libros, usuarios, préstamos y donaciones**.
Es el backend de la app móvil [BibliotecaClubLecturaApp](https://github.com/ciriandev/BibliotecaClubLecturaApp) (Flutter).

[![CI](https://github.com/ciriandev/BibliotecaClubLectura/actions/workflows/ci.yml/badge.svg)](https://github.com/ciriandev/BibliotecaClubLectura/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-9-512BD4)
![MySQL](https://img.shields.io/badge/MySQL-8-4479A1?logo=mysql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker&logoColor=white)
![Swagger](https://img.shields.io/badge/Swagger-85EA2D?logo=swagger&logoColor=black)

---

## 🧱 Arquitectura

```mermaid
flowchart LR
    App["📱 App Flutter<br/>(BibliotecaClubLecturaApp)"] -- HTTP / JSON --> API["⚙️ API REST<br/>ASP.NET Core 9"]
    API -- Entity Framework Core --> DB[("🗄️ MySQL 8")]
```

- **ASP.NET Core 9** con controladores y documentación automática con **Swagger / OpenAPI**.
- **Entity Framework Core 9** (proveedor Pomelo MySQL) con **migraciones**, que se aplican solas al arrancar.
- **DTOs con validación**: el cliente no tiene que enviar entidades completas, y los datos incorrectos se rechazan con `400 Bad Request`.
- **Configuración sin secretos en el repositorio**: la cadena de conexión llega por *user-secrets* o variable de entorno.
- **Docker Compose** para levantar API y base de datos con un solo comando.
- **Tests de integración** con xUnit contra un MySQL real, ejecutados en cada push con **GitHub Actions**.

---

## 📱 La app que la consume

Capturas de [BibliotecaClubLecturaApp](https://github.com/ciriandev/BibliotecaClubLecturaApp) (Flutter) funcionando contra esta API:

| Inicio | Libros | Detalle | Préstamos | Usuarios |
|:---:|:---:|:---:|:---:|:---:|
| <img src="https://raw.githubusercontent.com/ciriandev/BibliotecaClubLecturaApp/main/docs/capturas/01_inicio.png" width="160"> | <img src="https://raw.githubusercontent.com/ciriandev/BibliotecaClubLecturaApp/main/docs/capturas/02_libros.png" width="160"> | <img src="https://raw.githubusercontent.com/ciriandev/BibliotecaClubLecturaApp/main/docs/capturas/03_detalle.png" width="160"> | <img src="https://raw.githubusercontent.com/ciriandev/BibliotecaClubLecturaApp/main/docs/capturas/04_prestamos.png" width="160"> | <img src="https://raw.githubusercontent.com/ciriandev/BibliotecaClubLecturaApp/main/docs/capturas/05_usuarios.png" width="160"> |

---

## 🚀 Puesta en marcha

### Opción A · Docker (recomendada)

Requisitos: [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
docker compose up --build
```

Abre **http://localhost:5067** y verás Swagger para probar todos los endpoints.

### Opción B · En local con tu propio MySQL

Requisitos: [.NET 9 SDK](https://dotnet.microsoft.com/download) y MySQL 8.

```bash
cd BibliotecaAPI
dotnet user-secrets set "ConnectionStrings:BibliotecaDatabase" "server=localhost;database=biblioteca_clublectura;user=TU_USUARIO;password=TU_CONTRASEÑA"
dotnet user-secrets set "Jwt:Key" "una-clave-secreta-larga-de-al-menos-32-caracteres"
dotnet run --launch-profile http
```

La base de datos y las tablas se crean automáticamente la primera vez.

---

## 🧪 Tests

El proyecto `BibliotecaAPI.Tests` contiene **tests de integración con xUnit**: cada test arranca la API completa en memoria con `WebApplicationFactory` y le hace peticiones HTTP reales.

- Usan un **MySQL de verdad**: cada ejecución crea una base de datos temporal con nombre único (aplicando las migraciones) y la borra al terminar.
- Cubren el CRUD de libros, usuarios, préstamos y donaciones, la validación de los DTOs (`400 Bad Request`) y los casos de recurso inexistente (`404`).
- Comprueban la **autenticación**: registro, login, contraseñas guardadas con hash y qué endpoints exigen token (`AuthTests.cs`).
- Incluyen un **test de regresión** para un bug corregido (borrar un usuario eliminaba un libro).

Para ejecutarlos en local, indica la conexión a tu servidor MySQL (sin base de datos) en una variable de entorno:

```powershell
$env:BIBLIOTECA_TEST_MYSQL = "server=localhost;user=root;password=TU_CONTRASEÑA"
dotnet test
```

En GitHub, el workflow [`ci.yml`](.github/workflows/ci.yml) levanta un contenedor de MySQL 8, compila la solución y ejecuta los tests en cada push y pull request.

---

## 🔐 Autenticación (JWT)

| Ruta | Qué hace |
|---|---|
| `POST /api/auth/registro` | Crea una cuenta (`email` y `password` de al menos 8 caracteres). `409` si el email ya existe |
| `POST /api/auth/login` | Devuelve un **token JWT** válido durante 2 horas. `401` si las credenciales no son correctas |

El token se envía en cada petición con la cabecera `Authorization: Bearer <token>`. En Swagger, pulsa **Authorize** y pégalo.

- **Seguro por defecto**: todos los endpoints exigen token (*fallback policy*) salvo los marcados con `[AllowAnonymous]`.
- **Público**: el catálogo (`GET /api/libros`, `GET /api/libros/{id}` y su disponibilidad) y el propio registro/login.
- **Con token**: usuarios, préstamos y donaciones (contienen datos personales) y cualquier escritura.
- Las contraseñas se guardan con **hash PBKDF2 y sal** (`PasswordHasher` de ASP.NET Core Identity), nunca en claro.
- La clave que firma los tokens (`Jwt:Key`) no está en el repositorio: se configura con *user-secrets* o la variable `Jwt__Key`.

---

## 📡 Endpoints

Todos siguen el mismo patrón CRUD:

| Recurso | Ruta | Operaciones |
|---|---|---|
| Libros | `/api/libros` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |
| Usuarios | `/api/usuarios` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |
| Préstamos | `/api/prestamos` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |
| Donaciones | `/api/donaciones` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |

Además, `GET /api/libros/{id}/disponibilidad` devuelve los ejemplares totales, prestados y disponibles de un libro.

- Los préstamos se devuelven con los datos del **libro y del usuario** incluidos.
- Crear un préstamo o una donación sobre un libro o usuario que no existe devuelve `400` con un mensaje claro.

### 📦 Reglas de stock

- `Cantidad` son los ejemplares que tiene el club; un préstamo **activo** (estado distinto de `Devuelto`) ocupa uno.
- Prestar un libro sin ejemplares disponibles devuelve `409 Conflict`; devolver el préstamo libera el ejemplar.
- Las **donaciones suman ejemplares** al libro; borrarlas o editarlas los recalcula, sin dejar nunca menos ejemplares que préstamos activos (`409`).
- Toda esta lógica vive en `Services/StockService.cs` y se desarrolló con **TDD**: primero los tests (`StockTests.cs`), después el código.

En [`BibliotecaAPI/BibliotecaAPI.http`](BibliotecaAPI/BibliotecaAPI.http) tienes peticiones de ejemplo listas para lanzar desde Visual Studio o VS Code.

Ejemplo: registrar un préstamo

```http
POST /api/prestamos
Content-Type: application/json
Authorization: Bearer <token>

{
  "librosId": 1,
  "usuariosId": 1,
  "fechaPrestamo": "2025-01-15",
  "estado": "Prestado"
}
```

---

## 🗄️ Modelo de datos

```mermaid
erDiagram
    LIBROS ||--o{ PRESTADOS : "se presta en"
    USUARIOS ||--o{ PRESTADOS : "pide"
    LIBROS ||--o{ DONACIONES : "recibe"

    LIBROS {
        int LibrosId PK
        string Titulo
        string Autor
        string ISBN
        int Cantidad
    }
    USUARIOS {
        int UsuariosId PK
        string Nombre
        string Apellido
        string Email
        string Telefono
    }
    PRESTADOS {
        int PrestadosId PK
        int LibrosId FK
        int UsuariosId FK
        datetime FechaPrestamo
        datetime FechaDevolucion "opcional"
        string Estado
    }
    DONACIONES {
        int DonacionesId PK
        int LibrosId FK
        string Donante
        datetime FechaDonacion
        int CantidadDonada
    }
```

---

## 📁 Estructura

```
.github/workflows/ci.yml   # Pipeline de integración continua
BibliotecaClubLectura.sln
BibliotecaAPI/
├── Controllers/   # Endpoints REST (Auth, Libros, Usuarios, Préstamos, Donaciones)
├── DTOs/          # Objetos de entrada con validación
├── Data/          # DbContext y configuración de relaciones
├── Migrations/    # Migraciones de Entity Framework
├── Services/      # Reglas de negocio (stock) y generación de tokens JWT
├── Models/        # Entidades
├── Dockerfile
└── Program.cs
BibliotecaAPI.Tests/
├── Infraestructura/   # WebApplicationFactory y base de datos temporal
└── *Tests.cs          # Tests de integración por recurso
docker-compose.yml
```

---

## 🛣️ Próximos pasos

- [x] Lógica de stock: préstamos y donaciones actualizan los ejemplares disponibles (con TDD)
- [x] Tests de integración con xUnit y CI con GitHub Actions
- [x] Autenticación con JWT: registro, login y endpoints protegidos (con TDD)
- [ ] Roles: que solo un administrador pueda crear cuentas y borrar datos
- [ ] Paginación y búsqueda en `GET /api/libros`

---

## 👤 Autor

**Roberto Abalo**, desarrollador Full Stack .NET · [GitHub](https://github.com/ciriandev) · [LinkedIn](https://www.linkedin.com/in/roberto-abalo-rodr%C3%ADguez-25a79a3b/)
