# Informe · Catálogo Galáctico API

**Ignacio Andia** · Tecnologías Web 1 · .NET 10, MySQL, Docker y Render

- **Repositorio:** https://github.com/ignacio-andia/ProyectoGalacticoWebApi
- **Imagen pública (Docker Hub):** `ignaci05/catalogo-galactico-api:1.2`
- **Render:** https://catalogo-galactico-api-1-2.onrender.com (`/health` → `200 Healthy`)

## 1. Riesgos y correcciones

| Riesgo | Problema | Corrección |
|---|---|---|
| **1. IDOR**  | Con solo un ID se consultaban o modificaban credenciales, personajes y cards ajenos. | Las **credenciales** tienen dueño (quien crea el personaje): solo él o un administrador las crea y consulta; otros reciben `403`. Sin dueño, solo el administrador. Modificar personajes y cards es solo del administrador. |
| **2. Sin autenticación**  | Cualquiera podía borrar o revivir personajes y ejecutar misiones. | JWT y `[Authorize]` por rol (sección 2). |
| **3. Validaciones incompletas**  | Enums inexistentes, campos omitidos, valores negativos o sin máximo, muertos en misiones. | `Required`, `EnumDataType` y rangos: poder 1–10 000, peligrosidad 1–10, misiones 1–1 000 000; descripción 500; contraseña 8–70. Solo van vivos a misiones y no se cambian participantes de un evento simulado. |
| **4. Sin paginación**  | Los listados devuelven toda la tabla. | Pendiente: recibir `page` y `limit`. |
| **5. Sin límite de uso**  | Permitía fuerza bruta y sobrecarga. | Por IP y por minuto: 5 logins y 100 peticiones generales; luego `429`. En local: intentos 1–5 → `401`, el 6 → `429` y tras un minuto → `401`. |

## 2. Autenticación y autorización

Contraseñas con hash (`PasswordHasher`) y JWT de 60 minutos con id, nombre y rol (se validan emisor, audiencia, vencimiento y firma). El registro asigna `Usuario`; el administrador sale de los secretos.

**Acceso:** público: registro, login y `/health`. Con sesión: consultas y creación de personajes. Dueño o administrador: credenciales. Solo administrador: gestión de cards, eventos y misiones, y modificación de personajes.

"A" es el dueño del personaje y "B" otro usuario; el id `9999` no existe.

| Petición | Sin token | Usuario común | Administrador |
|---|---|---|---|
| `GET /api/Personaje` | 401 | 200 | 200 |
| `POST /api/Personaje` (válido) | 401 | 201 | 201 |
| `POST /api/CardsPersonaje` con `{}` | 401 | 403 | 400 |
| `DELETE /api/Personaje/9999` | 401 | 403 | 404 |
| `DELETE /api/Evento/9999/participante/9999` | 401 | 403 | 404 |
| `POST /api/Mision/9999/iniciar` | 401 | 403 | 404 |
| `GET /api/Credencial/{personaje de A}` | 401 | A: 200 / B: 403 | 200 |

**CORS:** solo se aceptan los orígenes configurados (`Cors__Origenes__0`). En **local, Docker y Render**, el *preflight* desde `http://localhost:5173` respondió 204 con `Access-Control-Allow-Origin`; desde `http://otro-sitio.com`, 204 sin esa cabecera.

## 3. Logs y errores

- **Serilog:** consola y `logs/backoffice-AAAAMMDD.log` (diario, 30 archivos); `logs/` está en `.gitignore`.
- **Middleware:** identificador por petición, huella del cliente, usuario, estado y duración. Cada `403` es `Warning` con el recurso pedido. No se registran contraseñas ni tokens.
- **Errores:** `ProblemDetails` sin traza (`409` conflicto, `503` sin base de datos, `500` imprevisto); el detalle queda en el log con el mismo `correlationId`.

El usuario 2 pide la credencial de un personaje del usuario 1 (`cid`, `ua` y `huella` abreviados):

```text
2026-11-29 20:08:14.170 -04:00 WRN cid=6b3b... ip=127.0.0.1 ua=[Mozilla/5.0...] huella=a318... Auditoria: usuario 2 intento CONSULTAR la credencial del personaje 12, que pertenece al usuario 1
2026-11-29 20:08:14.173 -04:00 WRN cid=6b3b... ip=127.0.0.1 ua=[Mozilla/5.0...] huella=a318... Acceso denegado (403) al recurso GET /api/Credencial/12. Usuario: 2, rol: Usuario
2026-11-29 20:08:14.175 -04:00 WRN cid=6b3b... ip=127.0.0.1 ua=[Mozilla/5.0...] huella=a318... HTTP GET /api/Credencial/12 respondio 403 en 15 ms. Usuario: 2, rol: Usuario
```

| Dato | Significado |
|---|---|
| Fecha, `-04:00`, `WRN` | Momento exacto, diferencia con UTC y nivel advertencia |
| `cid` | Une las tres líneas; se devuelve en `X-Correlation-Id` |
| `ip`, `ua`, `huella` | Dirección, navegador y resumen SHA-256 de ambos (relaciona, no identifica) |
| Líneas 1, 2 y 3 | Auditoría; recurso denegado; método, ruta, estado, duración, usuario y rol |

## 4. Lo que no se logró

- **Base de datos en la nube:** Filess.io falló por falta de espacio; en Render no funcionan las operaciones con datos (en Docker sí).
- Peticiones simultáneas pueden repetir una misión o simulación.
- Sin paginación ni defensa ante ataques desde muchas IPs.