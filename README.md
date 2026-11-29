# Catalogo Galactico - API REST

API REST desarrollada con ASP.NET Core Web API para administrar personajes, cards, eventos y misiones del universo Star Wars.

El proyecto permite gestionar la informacion de los personajes, sus caracteristicas, participaciones en eventos y misiones, asi como sus credenciales de acceso. Utiliza MySQL como sistema de almacenamiento y Entity Framework Core para la persistencia de datos.

---

## 1. Funcionalidades principales

### 1.1. Gestion de personajes

Permite administrar los personajes registrados en el catalogo.

Operaciones disponibles:

- Registrar personajes.
- Consultar todos los personajes.
- Consultar un personaje por su identificador.
- Actualizar la informacion de un personaje.
- Eliminar personajes.
- Modificar el estado de un personaje.

Los personajes cuentan con informacion como nombre, especie, faccion, afiliacion, estado, sensibilidad a la Fuerza, imagen y monedas.

### 1.2. Gestion de Cards

Cada personaje puede tener una card asociada con sus caracteristicas de combate.

La card contiene:

- Poder.
- Habilidad especial.
- Arma.
- Nivel de peligrosidad.

Operaciones disponibles:

- Registrar una card.
- Consultar todas las cards.
- Consultar una card por su identificador.
- Consultar la card de un personaje.
- Actualizar una card.
- Eliminar una card.

### 1.3. Gestion de eventos

Permite organizar eventos y administrar los personajes que participan en ellos.

Operaciones disponibles:

- Crear eventos.
- Consultar eventos.
- Consultar un evento por su identificador.
- Actualizar eventos.
- Agregar participantes.
- Retirar participantes.
- Consultar los participantes de un evento.
- Consultar los eventos de un personaje.
- Obtener el MVP de un evento.
- Simular enfrentamientos entre facciones.

La simulacion considera el poder de los participantes, sus facciones y un factor aleatorio que influye en el resultado.

Los personajes de la faccion perdedora mueren, mientras que los personajes neutrales no mueren como consecuencia del enfrentamiento.

### 1.4. Sistema de misiones

Sistema propio que permite crear y ejecutar misiones mediante la participacion de personajes.

Cada mision contiene:

- Nombre.
- Tipo.
- Nivel de dificultad.
- Descripcion.
- Poder minimo requerido.
- Recompensa en monedas.
- Estado.
- Resultado.

Operaciones disponibles:

- Crear misiones.
- Consultar todas las misiones.
- Agregar personajes como participantes.
- Ejecutar misiones.

Reglas principales:

- Una mision debe estar disponible para recibir participantes.
- Los personajes deben estar vivos.
- Los personajes deben tener una card registrada.
- Todos los participantes deben pertenecer a la misma faccion.
- Un personaje no puede participar simultaneamente en varias misiones disponibles.
- El poder total de los participantes debe alcanzar el minimo requerido.
- Una mision solamente puede ejecutarse una vez.

La probabilidad de exito se calcula considerando el poder total de los participantes y el nivel de dificultad de la mision. El resultado se determina aleatoriamente y la probabilidad se limita a un rango entre 5% y 95%.

Consecuencias de la ejecucion:

- Mision exitosa: cada participante puede terminar vivo o herido.
- Mision fallida: todos los participantes mueren.
- La recompensa se distribuye entre los participantes vivos o heridos.
- Los personajes muertos no reciben monedas.

La ejecucion utiliza una transaccion de base de datos para mantener consistentes los cambios realizados durante la mision.

### 1.5. Gestion de credenciales

Permite registrar y consultar credenciales asociadas a los personajes.

Las credenciales contienen:

- Codigo de acceso.
- Canal de comunicacion.

Para proteger la informacion se utilizan dos mecanismos:

- El codigo de acceso se almacena mediante hash utilizando `PasswordHasher`.
- El canal de comunicacion se almacena cifrado mediante AES-GCM.

Al consultar las credenciales, el canal de comunicacion se descifra antes de devolverlo mediante la API.

El hash del codigo de acceso nunca se incluye en las respuestas de la API.

---

## 2. Tecnologias utilizadas

| Tecnologia                       | Uso                                                    |
| -------------------------------- | ------------------------------------------------------ |
| C#                               | Lenguaje de programacion                               |
| .NET 10                          | Plataforma de desarrollo                               |
| ASP.NET Core Web API             | Desarrollo de la API REST                              |
| Entity Framework Core            | ORM y persistencia de datos                            |
| Pomelo.EntityFrameworkCore.MySql | Proveedor de MySQL para EF Core                        |
| MySQL 8.0.36                     | Sistema gestor de base de datos                        |
| Swashbuckle.AspNetCore           | Generacion de documentacion Swagger                    |
| AES-GCM                          | Cifrado de informacion sensible                        |
| PasswordHasher                   | Hash de codigos de acceso                              |
| Secret Manager                   | Almacenamiento local de secretos durante el desarrollo |
| JWT Bearer                       | Autenticacion mediante tokens                          |
| Serilog                          | Registro de eventos                                    |

---

## 3. Arquitectura del proyecto

El proyecto utiliza una arquitectura organizada por responsabilidades.

```text
ProyectoGalacticoWebApi/
│
├── Controllers/
│   ├── PersonajeController.cs
│   ├── CardsPersonajeController.cs
│   ├── EventoController.cs
│   ├── MisionController.cs
│   └── CredencialController.cs
│
├── Data/
│   └── AppDbContext.cs
│
├── Dtos/
│
├── Migrations/
│
├── Models/
│
├── Results/
│   └── ResultadoOperacion.cs
│
├── Services/
│   ├── Interfaces/
│   ├── PersonajeService.cs
│   ├── CardsPersonajeService.cs
│   ├── EventoService.cs
│   ├── MisionService.cs
│   ├── CredencialService.cs
│   └── CifradoService.cs
│
├── Properties/
│
├── Program.cs
├── appsettings.json
├── .gitignore
└── README.md
```

### Responsabilidades

**Controllers:** reciben las solicitudes HTTP, llaman a los servicios correspondientes y devuelven las respuestas HTTP.

**Services:** contienen la logica de negocio y las operaciones relacionadas con cada modulo.

**Interfaces:** definen los contratos de los servicios y permiten aplicar inyeccion de dependencias.

**DTOs:** definen los datos que reciben y devuelven los endpoints, separando las entidades de las solicitudes HTTP.

**Models:** representan las entidades utilizadas por el sistema.

**Data:** contiene `AppDbContext`, encargado de configurar las entidades y relaciones de Entity Framework Core.

**Migrations:** almacenan los cambios realizados sobre el esquema de la base de datos.

**Results:** contiene `ResultadoOperacion<T>`, utilizado para comunicar resultados y errores entre los servicios y los controladores.

---

## 4. Modelo de datos

El sistema cuenta con las siguientes entidades principales:

| Entidad             | Descripcion                                           |
| ------------------- | ----------------------------------------------------- |
| Personaje           | Almacena la informacion de cada personaje.            |
| CardsPersonaje      | Contiene las caracteristicas y atributos de combate.  |
| Evento              | Representa los eventos del catalogo.                  |
| ParticipaEvento     | Relaciona personajes con eventos.                     |
| Mision              | Almacena las misiones disponibles y sus resultados.   |
| ParticipaMision     | Relaciona personajes con misiones.                    |
| CredencialPersonaje | Almacena las credenciales asociadas a cada personaje. |
| Usuario             | Cuenta de acceso con nombre, contraseña (hash) y rol. |

### Relaciones

- Personaje - CardsPersonaje: relacion uno a uno (1:1).
- Personaje - CredencialPersonaje: relacion uno a uno (1:1).
- Personaje - Evento: relacion muchos a muchos (N) mediante ParticipaEvento.
- Personaje - Mision: relacion muchos a muchos (N) mediante ParticipaMision.
- Usuario - Personaje: relacion uno a muchos (1:N). El personaje puede no tener dueño.

Las relaciones y restricciones se configuran mediante `AppDbContext`.

---

## 5. Requisitos previos

- .NET SDK 10.
- MySQL Server 8.0 o compatible, iniciado.
- MySQL Workbench u otra herramienta para administrar MySQL.
- Git.
- PowerShell (para los comandos de esta guia).

Instalar la herramienta de Entity Framework Core:

```powershell
dotnet tool install --global dotnet-ef
```

---

## 6. Instalacion y configuracion

Seguir los pasos en orden.

### 6.1. Clonar y restaurar

```powershell
git clone https://github.com/ignacio-andia/ProyectoGalacticoWebApi.git
```

```powershell
cd ProyectoGalacticoWebApi
```

```powershell
dotnet restore
```

Todos los comandos siguientes se ejecutan en la carpeta que contiene el archivo `.csproj`.

### 6.2. Crear la base de datos y el usuario MySQL

Ejecutar en MySQL Workbench, reemplazando `<CONTRASENA_BD>`:

```sql
CREATE DATABASE catalogo_galactico_db CHARACTER SET utf8mb4;

CREATE USER 'galactico_user'@'localhost'
IDENTIFIED BY '<CONTRASENA_BD>';

GRANT ALL PRIVILEGES ON catalogo_galactico_db.*
TO 'galactico_user'@'localhost';

FLUSH PRIVILEGES;
```

### 6.3. Configurar los secretos

Los secretos no vienen en el repositorio: hay que crearlos en cada computadora. Configurar **todos** antes de aplicar las migraciones.

Conexion a la base de datos:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=catalogo_galactico_db;User=galactico_user;Password=<CONTRASENA_BD>;"
```

Crear la funcion que genera claves aleatorias de 32 bytes:

```powershell
function New-ClaveBase64 { $b = New-Object byte[] 32; $r = [System.Security.Cryptography.RandomNumberGenerator]::Create(); $r.GetBytes($b); $r.Dispose(); [Convert]::ToBase64String($b) }
```

Clave de cifrado de las credenciales:

```powershell
dotnet user-secrets set "Cifrado:Clave" (New-ClaveBase64)
```

Clave de firma de los tokens (distinta de la anterior):

```powershell
dotnet user-secrets set "Jwt:Clave" (New-ClaveBase64)
```

Administrador inicial:

```powershell
dotnet user-secrets set "Admin:NombreUsuario" "admin"
```

```powershell
dotnet user-secrets set "Admin:Password" "<CONTRASENA_ADMIN>"
```

**Importante:** no compartir estos valores. Si se cambia `Cifrado:Clave`, los datos ya cifrados no podran descifrarse.

---

## 7. Migraciones de Entity Framework Core

Crear las tablas:

```powershell
dotnet ef database update
```

Las migraciones ya estan en el repositorio: no hay que generarlas de nuevo.

---

## 8. Ejecucion del proyecto

```powershell
dotnet run --launch-profile http
```

Abrir Swagger en:

```text
http://localhost:5126/swagger
```

Al arrancar, la API crea el administrador si todavia no existe ninguno. Si ya existe, cambiar los secretos `Admin` no modifica la cuenta.

### 8.1. Iniciar sesion en Swagger

1. Administrador: usar `POST /api/Usuario/login` con `nombre` y `password` configurados.
2. Usuario comun: registrarse en `POST /api/Usuario/registro` (campos `nombre` y `paswordHash`, donde se escribe la contraseña) y luego iniciar sesion.
3. Copiar solo el valor de `token`, sin comillas.
4. Pulsar **Authorize**, pegarlo y confirmar. No escribir la palabra `Bearer`.

Para cambiar de usuario, pulsar **Logout** en Authorize y pegar el otro token.

### 8.2. Problemas comunes

| Mensaje o sintoma | Solucion |
| --- | --- |
| `Falta el secreto ...` o falta la cadena de conexion | Revisar el paso 6.3 |
| `Table ... doesn't exist` | Ejecutar `dotnet ef database update` |
| Error de `caching_sha2_password` | En desarrollo local, agregar `AllowPublicKeyRetrieval=True;` a la cadena de conexion |
| No se puede iniciar sesion como admin | Configurar los secretos `Admin` y reiniciar la API |
| 401 | Falta el token o ya vencio: iniciar sesion de nuevo |
| 403 | El usuario no tiene permiso para esa operacion |
| 429 | Esperar un minuto |

---


## 9. Documentacion de endpoints y permisos

La API cuenta con documentacion generada mediante Swagger.

| Controlador              | Ruta base             |
| ------------------------ | --------------------- |
| UsuarioController        | `/api/Usuario`        |
| PersonajeController      | `/api/Personaje`      |
| CardsPersonajeController | `/api/CardsPersonaje` |
| EventoController         | `/api/Evento`         |
| MisionController         | `/api/Mision`         |
| CredencialController     | `/api/Credencial`     |

| Operacion | Sin sesion | Usuario | Admin |
| --- | --- | --- | --- |
| Registro y login | Si | Si | Si |
| Consultas (excepto credenciales) | No | Si | Si |
| Crear personajes | No | Si | Si |
| Credenciales | No | Solo las propias | Todas |
| Demas operaciones de escritura | No | No | Si |

---

## 10. Seguridad y proteccion de datos

- **Autenticacion:** tokens JWT firmados con HMAC-SHA256, validos 60 minutos.
- **Autorizacion:** roles `Usuario` y `Admin`; las credenciales solo las gestiona el dueño o un admin.
- **Contraseñas y codigos de acceso:** almacenados como hash con `PasswordHasher`.
- **Canal de comunicacion:** cifrado con AES-GCM (clave de 256 bits).
- **Limite de peticiones:** 100 por minuto por IP; 5 por minuto en el login.
- **CORS:** solo los origenes de `Cors:Origenes` en `appsettings.json`. Se puede cambiar con la variable de entorno `Cors__Origenes__0`.
- **Secretos:** se guardan con Secret Manager y no deben subirse a GitHub.

### Limitaciones

- Los listados no tienen paginacion.
- El limite por IP aun no esta adaptado para funcionar detras de un proxy.

---

## 11. Componente propio: Sistema de Misiones

El Sistema de Misiones constituye una funcionalidad propia desarrollada para ampliar el catalogo original.

Permite crear misiones, asignar personajes y ejecutar operaciones con resultados aleatorios condicionados por el poder de los participantes y la dificultad.

El sistema administra:

- Estados de las misiones.
- Participantes.
- Requisitos de poder.
- Probabilidad de exito.
- Resultados de ejecucion.
- Consecuencias sobre los personajes.
- Distribucion de recompensas.

La ejecucion de una mision actualiza los estados de los personajes y sus monedas dentro de una transaccion de base de datos.

---

## 12. Consideraciones para el desarrollo

- No almacenar contrasenas ni claves de cifrado dentro del codigo fuente.
- No subir archivos locales de configuracion con secretos.
- Mantener las migraciones dentro del repositorio.
- Ejecutar `dotnet ef database update` despues de clonar el proyecto y configurar la conexion.
- Verificar que MySQL este iniciado antes de ejecutar la API.
- Mantener la clave de cifrado original para poder descifrar los datos almacenados.
- Realizar commits descriptivos al incorporar cambios.

---

## 13. Autor

Proyecto academico desarrollado para la asignatura Tecnologias Web 1.

**Proyecto:** Catalogo Galactico - API REST.

**Tecnologias principales:** ASP.NET Core Web API, Entity Framework Core y MySQL.
