# 📚 Biblioteca Club de Lectura — API REST

API REST para gestionar la biblioteca de un club de lectura: **libros, usuarios, préstamos y donaciones**.
Es el backend de la app móvil [BibliotecaClubLecturaApp](https://github.com/ciriandev/BibliotecaClubLecturaApp) (Flutter).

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
dotnet run --launch-profile http
```

La base de datos y las tablas se crean automáticamente la primera vez.

---

## 📡 Endpoints

Todos siguen el mismo patrón CRUD:

| Recurso | Ruta | Operaciones |
|---|---|---|
| Libros | `/api/libros` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |
| Usuarios | `/api/usuarios` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |
| Préstamos | `/api/prestamos` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |
| Donaciones | `/api/donaciones` | `GET` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` |

- Los préstamos se devuelven con los datos del **libro y del usuario** incluidos.
- Crear un préstamo o una donación sobre un libro o usuario que no existe devuelve `400` con un mensaje claro.

En [`BibliotecaAPI/BibliotecaAPI.http`](BibliotecaAPI/BibliotecaAPI.http) tienes peticiones de ejemplo listas para lanzar desde Visual Studio o VS Code.

Ejemplo: registrar un préstamo

```http
POST /api/prestamos
Content-Type: application/json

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
BibliotecaAPI/
├── Controllers/   # Endpoints REST (Libros, Usuarios, Préstamos, Donaciones)
├── DTOs/          # Objetos de entrada con validación
├── Data/          # DbContext y configuración de relaciones
├── Migrations/    # Migraciones de Entity Framework
├── Models/        # Entidades
├── Dockerfile
└── Program.cs
docker-compose.yml
```

---

## 🛣️ Próximos pasos

- [ ] Lógica de stock: que préstamos y donaciones actualicen los ejemplares disponibles
- [ ] Tests de integración con xUnit
- [ ] Autenticación con JWT
- [ ] Paginación y búsqueda en `GET /api/libros`

---

## 👤 Autor

**Roberto Abalo**, desarrollador Full Stack .NET · [GitHub](https://github.com/ciriandev) · [LinkedIn](https://www.linkedin.com/in/roberto-abalo-rodr%C3%ADguez-25a79a3b/)
