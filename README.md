# Catálogo Galáctico · API REST

API REST en ASP.NET Core (.NET 10) para administrar personajes, cards, eventos, misiones y credenciales del universo Star Wars, con autenticación JWT, base de datos MySQL, logs y despliegue con Docker.

- **Demostración en Render:** https://catalogo-galactico-api-1-2.onrender.com/health (sin base de datos: solo responde la salud y las validaciones de acceso)
- **Imagen pública:** `ignaci05/catalogo-galactico-api:1.2`

## Contenido

1. [Elegir cómo ejecutarlo](#1-elegir-cómo-ejecutarlo)
2. [Clonar el proyecto](#2-clonar-el-proyecto)
3. [Opción A: Docker](#3-opción-a-docker-recomendada)
4. [Opción B: instalación local](#4-opción-b-instalación-local)
5. [Primer uso](#5-primer-uso)
6. [Problemas comunes](#6-problemas-comunes)
7. [Variables de configuración](#7-variables-de-configuración)
8. [Funcionalidades y reglas](#8-funcionalidades-y-reglas)
9. [Endpoints y permisos](#9-endpoints-y-permisos)
10. [Modelo de datos](#10-modelo-de-datos)
11. [Arquitectura](#11-arquitectura)
12. [Seguridad, logs y errores](#12-seguridad-logs-y-errores)
13. [Despliegue en Docker Hub y Render](#13-despliegue-en-docker-hub-y-render)
14. [Limitaciones](#14-limitaciones)

---

## 1. Elegir cómo ejecutarlo

| | Opción A: Docker | Opción B: local |
|---|---|---|
| Se instala | Git y Docker Desktop | Git, .NET SDK 10 y MySQL Server 8 |
| Base de datos y tablas | Se crean solas | Se crean con SQL y `dotnet ef` |
| Dirección de Swagger | http://localhost:8080/swagger | http://localhost:5126/swagger |
| Usar cuando | Solo se quiere hacerlo correr | Se va a programar o depurar |

Los comandos están escritos para **PowerShell**.

> **Importante:** el repositorio no incluye claves ni datos. En cada computadora se crean secretos nuevos y la base empieza vacía.

---

## 2. Clonar el proyecto

```powershell
git clone https://github.com/ignacio-andia/ProyectoGalacticoWebApi.git
```

```powershell
cd ProyectoGalacticoWebApi
```

Todos los comandos siguientes se ejecutan en esta carpeta (donde está `ProyectoGalacticoWebApi.csproj`).

---

## 3. Opción A: Docker (recomendada)

### 3.1. Requisitos

Instalar [Docker Desktop](https://www.docker.com/products/docker-desktop/), abrirlo y esperar a que indique que está en ejecución.

```powershell
docker version
```

Debe mostrar las secciones `Client` y `Server`. En Windows puede ser necesario activar WSL 2 y la característica *Plataforma de máquina virtual*, y reiniciar.

### 3.2. Crear el archivo `.env`

```powershell
Copy-Item .env.example .env
```

Crear la función que genera claves y ejecutarla **dos veces** (una clave para cada variable):

```powershell
function New-ClaveBase64 { $b = New-Object byte[] 32; $r = [System.Security.Cryptography.RandomNumberGenerator]::Create(); $r.GetBytes($b); $r.Dispose(); [Convert]::ToBase64String($b) }
```

```powershell
New-ClaveBase64
```

```powershell
notepad .env
```

Completar los valores vacíos y guardar:

| Variable | Qué escribir |
|---|---|
| `MYSQL_ROOT_PASSWORD` | Contraseña del administrador de MySQL |
| `MYSQL_PASSWORD` | Contraseña del usuario de la aplicación |
| `ConnectionStrings__DefaultConnection` | Escribir esa misma contraseña después de `Password=` y antes de `;` |
| `Jwt__Clave` | Primera clave generada |
| `Cifrado__Clave` | Segunda clave generada |
| `Admin__Password` | Contraseña del administrador de la API |
| `ASPNETCORE_ENVIRONMENT` | `Development` para tener Swagger; `Production` lo oculta |

Reglas: en las contraseñas usar solo **letras y números** (símbolos como `;`, `$`, `#` o comillas rompen la configuración), sin espacios alrededor de `=`.

### 3.3. Levantar los contenedores

```powershell
docker compose up -d --build
```

La primera vez tarda varios minutos. La API espera a que MySQL esté listo, crea las tablas y el administrador.

```powershell
docker compose ps
```

Los dos servicios (`db` y `api`) deben aparecer como `healthy`.

```powershell
Invoke-RestMethod http://localhost:8080/health
```

Debe responder `Healthy`. Swagger: http://localhost:8080/swagger

### 3.4. Comandos de uso diario

| Acción | Comando |
|---|---|
| Ver los logs | `docker compose logs -f api` |
| Detener (conserva los datos) | `docker compose down` |
| Volver a iniciar | `docker compose up -d` |
| Aplicar cambios del código | `docker compose up -d --build` |
| Borrar contenedores **y todos los datos** | `docker compose down -v` |

Para ver la base desde MySQL Workbench: servidor `127.0.0.1`, puerto `3307`, usuario `galactico_user`.

---

## 4. Opción B: instalación local

### 4.1. Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- MySQL Server 8.0 o compatible, iniciado
- MySQL Workbench u otra herramienta SQL

```powershell
dotnet --version
```

Debe comenzar con `10.`.

### 4.2. Restaurar paquetes e instalar `dotnet-ef`

```powershell
dotnet restore
```

```powershell
dotnet tool install --global dotnet-ef --version 10.0.13
```

Si ya estaba instalada, se puede conservar. Después de instalarla, abrir una terminal nueva si el comando `dotnet ef` no se reconoce. La advertencia `NU1902` sobre `MySqlConnector` no impide compilar.

### 4.3. Crear la base de datos y el usuario

Ejecutar en MySQL Workbench, reemplazando `<CONTRASENA_BD>`:

```sql
CREATE DATABASE catalogo_galactico_db CHARACTER SET utf8mb4;

CREATE USER 'galactico_user'@'localhost' IDENTIFIED BY '<CONTRASENA_BD>';

GRANT ALL PRIVILEGES ON catalogo_galactico_db.* TO 'galactico_user'@'localhost';

FLUSH PRIVILEGES;
```

### 4.4. Configurar los secretos

Reemplazar los valores entre `< >`. Configurarlos **todos antes** de crear las tablas.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=catalogo_galactico_db;User=galactico_user;Password=<CONTRASENA_BD>;"
```

La función y los dos comandos siguientes deben ejecutarse en la **misma ventana**:

```powershell
function New-ClaveBase64 { $b = New-Object byte[] 32; $r = [System.Security.Cryptography.RandomNumberGenerator]::Create(); $r.GetBytes($b); $r.Dispose(); [Convert]::ToBase64String($b) }
```

```powershell
dotnet user-secrets set "Cifrado:Clave" (New-ClaveBase64)
```

```powershell
dotnet user-secrets set "Jwt:Clave" (New-ClaveBase64)
```

```powershell
dotnet user-secrets set "Admin:NombreUsuario" "admin"
```

```powershell
dotnet user-secrets set "Admin:Password" "<CONTRASENA_ADMIN>"
```

### 4.5. Crear las tablas

```powershell
dotnet ef database update
```

Debe terminar con `Done.`. Las migraciones ya están en el repositorio: no hay que generarlas.

### 4.6. Ejecutar

```powershell
dotnet run --launch-profile http
```

Swagger: http://localhost:5126/swagger · Salud: http://localhost:5126/health · Se detiene con `Ctrl+C`.

---

## 5. Primer uso

Al arrancar con la base disponible, la API crea el administrador si todavía no existe ninguno. Cambiar después los valores `Admin` no modifica la cuenta ya creada.

### 5.1. Iniciar sesión en Swagger

1. Ejecutar `POST /api/Usuario/login`:

```json
{ "nombre": "admin", "password": "<CONTRASENA_ADMIN>" }
```

2. Copiar solo el valor de `token`, sin comillas.
3. Pulsar **Authorize**, pegarlo sin escribir `Bearer` y confirmar.

El token dura 60 minutos. Para cambiar de usuario: **Authorize** → **Logout**.

Para crear un usuario común, usar `POST /api/Usuario/registro`. El campo se llama `paswordHash`, pero ahí se escribe la contraseña (de 8 a 70 caracteres):

```json
{ "nombre": "alumno", "paswordHash": "<CONTRASENA>" }
```

### 5.2. Datos de ejemplo

Valores de facción: `0` Rebelde, `1` Imperio, `2` Neutral. Valores de estado: `0` Vivo, `1` Muerto, `2` Desconocido, `3` Herido.

`POST /api/Personaje`

```json
{ "nombre": "Luke", "especie": "Humano", "faccion": 0, "afiliacion": "Alianza", "fuerzaSensitiva": true, "imagenUrl": "https://example.com/luke.png" }
```

`POST /api/CardsPersonaje` (administrador; usar el `id` del personaje creado)

```json
{ "poder": 900, "habilidadEspecial": "La Fuerza", "arma": "Sable de luz", "nivelDePeligrosidad": 8, "personajeId": 1 }
```

`POST /api/Credencial/{personajeId}` (dueño o administrador)

```json
{ "codigoAcceso": "<CODIGO>", "canalDeComunicacion": "frecuencia-7" }
```

`POST /api/Evento` (administrador)

```json
{ "nombre": "Batalla de Yavin", "fecha": 0, "ubicacion": "Yavin 4", "descripcion": "Ataque a la Estrella de la Muerte" }
```

`POST /api/Mision` (administrador)

```json
{ "nombre": "Rescate", "tipo": "Infiltración", "nivelDeDificultad": 3, "descripcion": "Rescatar a un prisionero", "poderMinimo": 500, "recompensa": 1000 }
```

**Probar un evento:** crear un personaje Rebelde y otro Imperio, darles card, inscribirlos en el evento y ejecutar `simular`. Luego consultar `mvp`.

**Probar una misión:** crearla, inscribir personajes vivos con card y de la misma facción, y ejecutar `iniciar`.

---

## 6. Problemas comunes

| Síntoma | Solución |
|---|---|
| `Falta el secreto ...` o falta la cadena de conexión | Local: paso 4.4. Docker: revisar `.env` |
| `Access denied for user` | La contraseña de MySQL no coincide con la cadena de conexión |
| Cambié la contraseña en `.env` y Docker sigue fallando | MySQL guarda la contraseña inicial. Si los datos no importan: `docker compose down -v` y volver a levantar |
| `Table ... doesn't exist` | Local: `dotnet ef database update`. Docker: `BaseDatos__MigrarAlIniciar=true` |
| Error de `caching_sha2_password` | Solo en desarrollo: agregar `AllowPublicKeyRetrieval=True;` a la cadena |
| `Operation CREATE USER failed` | El usuario ya existe: continuar con `GRANT` o usar `ALTER USER` para cambiar su contraseña |
| El puerto ya está en uso | Cerrar el programa que usa 8080, 3307 o 5126, o cambiar el puerto en `docker-compose.yml` |
| `/swagger` responde 404 | Poner `ASPNETCORE_ENVIRONMENT=Development` y ejecutar `docker compose up -d` |
| `docker` no conecta con el motor | Abrir Docker Desktop y esperar |
| No puedo iniciar sesión como admin | Revisar los valores `Admin` y reiniciar. Si ya existía un administrador, conserva su contraseña original |
| `503` | La base de datos no está disponible: revisar que MySQL esté iniciado |
| `401` / `403` / `429` | Falta o venció el token / sin permiso / esperar un minuto |

---

## 7. Variables de configuración

En local se escriben con `:` (secretos) y en Docker o Render con `__` (variables de entorno).

| Variable | Obligatoria | Descripción |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | Sí | Conexión a MySQL |
| `Jwt__Clave` | Sí | Clave en Base64 para firmar tokens |
| `Cifrado__Clave` | Sí | Clave de 32 bytes en Base64 para cifrar credenciales |
| `Jwt__Emisor`, `Jwt__Audiencia` | Incluidas en `appsettings.json` | Emisor y audiencia del token |
| `Admin__NombreUsuario`, `Admin__Password` | Para crear el primer admin | Administrador inicial |
| `Cors__Origenes__0` | No (`http://localhost:5173`) | Origen permitido desde el navegador |
| `BaseDatos__MigrarAlIniciar` | No (`false`) | Crea o actualiza las tablas al arrancar |
| `Proxy__Saltos` | No (`0`) | Cantidad de proxies delante de la API, para obtener la IP real |
| `ASPNETCORE_ENVIRONMENT` | No | `Development` habilita Swagger |

> Si se pierde o cambia `Cifrado__Clave`, las credenciales ya guardadas no podrán descifrarse. Para trasladar datos a otra computadora hay que llevar la base **y** esa clave.

---

## 8. Funcionalidades y reglas

### Personajes y cards
- Registrar, consultar, actualizar, eliminar y cambiar el estado de personajes. Cada uno tiene nombre, especie, facción, afiliación, estado, sensibilidad a la Fuerza, imagen y monedas (empiezan en 0).
- Quien crea un personaje queda como su dueño.
- Cada personaje puede tener una card: poder (1–10 000), habilidad especial, arma y peligrosidad (1–10).

### Eventos
- Crear, consultar y actualizar eventos; agregar y retirar participantes vivos con card.
- Para simular se necesita al menos un Rebelde y un Imperial vivos. Gana la facción con más poder tras un factor aleatorio entre 0.90 y 1.10.
- Los participantes de la facción perdedora mueren; los neutrales no combaten.
- Un evento se simula una vez y después no se pueden cambiar sus participantes.
- El MVP es el sobreviviente no neutral con más poder.

### Misiones (componente propio)
- Una misión disponible admite personajes vivos, con card, de la misma facción y que no estén en otra misión disponible.
- Se ejecuta una vez, si el poder total alcanza el mínimo.
- Probabilidad de éxito: `50 + ((poder total - mínimo) / mínimo × 20) - (dificultad × 5)`, limitada entre 5 % y 95 %.
- Con éxito, cada participante termina vivo (70 %) o herido (30 %) y se reparte la recompensa. Si falla, todos mueren.
- La ejecución usa una transacción de base de datos.

### Credenciales
- Código de acceso guardado como hash y canal de comunicación cifrado con AES-GCM.
- Al consultarlas, el canal se descifra; el hash nunca se devuelve.

---

## 9. Endpoints y permisos

**Público** = sin sesión · **Usuario** = con token · **Dueño** = dueño del personaje o admin · **Admin** = solo administrador.

| Método y ruta | Permiso |
|---|---|
| `GET /health` | Público |
| `POST /api/Usuario/registro` · `POST /api/Usuario/login` | Público |
| `GET /api/Personaje` · `GET /api/Personaje/{id}` · `POST /api/Personaje` | Usuario |
| `PUT` · `DELETE /api/Personaje/{id}` · `PATCH /api/Personaje/{id}/estado` | Admin |
| `GET /api/CardsPersonaje` · `GET .../{id}` · `GET .../personaje/{personajeId}` | Usuario |
| `POST /api/CardsPersonaje` · `PUT` · `DELETE .../{id}` | Admin |
| `GET /api/Evento` · `GET .../{id}` · `GET .../personaje/{personajeId}` | Usuario |
| `GET /api/Evento/{eventoId}/participantes` · `GET /api/Evento/{eventoId}/mvp` | Usuario |
| `POST /api/Evento` · `PUT /api/Evento/{id}` · `POST /api/Evento/{eventoId}/simular` | Admin |
| `POST` · `DELETE /api/Evento/{eventoId}/participante/{personajeId}` | Admin |
| `GET /api/Mision` | Usuario |
| `POST /api/Mision` · `POST /api/Mision/{id}/participantes/{personajeId}` · `POST /api/Mision/{id}/iniciar` | Admin |
| `GET` · `POST /api/Credencial/{personajeId}` | Dueño |

---

## 10. Modelo de datos

| Entidad | Descripción | Relación |
|---|---|---|
| `Usuario` | Cuenta con contraseña (hash) y rol | 1:N con Personaje (puede no tener dueño) |
| `Personaje` | Información del personaje | — |
| `CardsPersonaje` | Atributos de combate | 1:1 con Personaje |
| `CredencialPersonaje` | Credenciales protegidas | 1:1 con Personaje |
| `Evento` / `ParticipaEvento` | Eventos y participantes | N:M con Personaje |
| `Mision` / `ParticipaMision` | Misiones y participantes | N:M con Personaje |

---

## 11. Arquitectura

```text
ProyectoGalacticoWebApi/
├── Controllers/    Reciben las peticiones y devuelven respuestas HTTP
├── Services/       Lógica de negocio, tokens y cifrado (contratos en Interfaces/)
├── Dtos/           Datos de entrada y salida
├── Models/         Entidades y enumeraciones
├── Data/           AppDbContext y SembradorAdmin
├── Migrations/     Historial del esquema de la base
├── Middlewares/    Contexto de la petición y manejo global de errores
├── Results/        ResultadoOperacion<T>
├── Properties/     Perfiles de ejecución
├── Program.cs      Configuración y orden de los componentes
├── appsettings.json
├── Dockerfile  ·  .dockerignore  ·  docker-compose.yml
├── .env.example    Plantilla de variables sin secretos
├── informe.md      Informe de la práctica
└── README.md
```

**Tecnologías:** C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, Pomelo (MySQL), MySQL 8, JWT, Serilog, Swashbuckle, Docker.

---

## 12. Seguridad, logs y errores

- Contraseñas y códigos de acceso con `PasswordHasher`; canal de comunicación con AES-GCM de 256 bits.
- JWT firmado con HMAC-SHA256, válido 60 minutos, con roles `Usuario` y `Admin`.
- Límite por IP: 100 peticiones por minuto y 5 intentos de login por minuto.
- CORS: solo los orígenes configurados.
- **Logs:** consola y `logs/backoffice-AAAAMMDD.log` (uno por día, 30 archivos). En Docker: `docker compose exec api ls /app/logs`.
- Cada petición tiene un identificador, devuelto en la cabecera `X-Correlation-Id`, para buscarla en el log.
- Los errores no controlados responden con `ProblemDetails` sin la traza: `409` conflicto, `503` base no disponible, `500` error interno.
- No subir `.env` ni claves al repositorio, y no mostrarlas en capturas.

---

## 13. Despliegue en Docker Hub y Render

Publicar una versión nueva (reemplazar `<VERSION>` y usar una cuenta propia si no es la del autor):

```powershell
docker login
```

```powershell
docker build -t ignaci05/catalogo-galactico-api:<VERSION> .
```

```powershell
docker push ignaci05/catalogo-galactico-api:<VERSION>
```

En Render: **New → Web Service → Existing Image**, indicar la imagen, plan *Free* y *Health Check Path* `/health`. Variables:

| Variable | Valor |
|---|---|
| `PORT` | `8080` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `Jwt__Clave`, `Cifrado__Clave` | Claves nuevas |
| `Jwt__Emisor` | `CatalogoGalacticoApi` |
| `Jwt__Audiencia` | `CatalogoGalacticoClientes` |
| `ConnectionStrings__DefaultConnection` | Base en la nube; sin base, una cadena ficticia |
| `BaseDatos__MigrarAlIniciar` | `true` solo si hay base en la nube |
| `Cors__Origenes__0` | Dirección del cliente web |
| `Proxy__Saltos` | Ajustar hasta que el log muestre la IP pública del cliente; no usar un número mayor |

Para usar una versión nueva, cambiar la imagen en los ajustes del servicio y desplegar. El plan gratuito se suspende sin uso y la primera petición tarda.

---

## 14. Limitaciones

- La demostración en Render no tiene base de datos.
- Los listados no tienen paginación.
- Peticiones simultáneas pueden iniciar una misión o simular un evento más de una vez.
- El límite por IP lo comparten los usuarios de una misma red y no frena ataques desde muchas IPs.

---

**Autor:** Ignacio Andia · Proyecto académico de Tecnologías Web 1.