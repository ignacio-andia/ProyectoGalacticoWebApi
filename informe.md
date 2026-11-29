# Riesgos identificados en el Backend

### Riesgo 1: Vulnerabilidad IDOR (Insecure Direct Object Reference)

Se identificaron endpoints que permiten consultar, modificar o eliminar registros únicamente conociendo su identificador (ID), sin verificar adecuadamente si el usuario autenticado tiene permisos para acceder a dichos recursos. Esto podría permitir que un usuario manipule información perteneciente a otros usuarios.

**Endpoints afectados:**
- `GET /api/Credencial/{personajeId}`
- `PUT` y `DELETE /api/Personaje/{id}`
- `PATCH /api/Personaje/{id}/estado`
- `PUT` y `DELETE /api/CardsPersonaje/{id}`

**Mitigación:** Implementar controles de autorización a nivel de recurso, verificando que el usuario tenga permisos sobre cada registro antes de permitir su consulta, modificación o eliminación.

### Riesgo 2: Falta de autenticación y autorización en endpoints sensibles

Se identificaron operaciones sensibles que pueden ejecutarse sin controles de acceso adecuados. Un cliente con acceso a la API podría eliminar personajes, modificar poderes, cambiar estados de personajes (incluyendo revivir personajes fallecidos) o ejecutar misiones sin las restricciones correspondientes.

**Impacto:** Manipulación no autorizada de datos y alteración de las reglas de negocio del sistema.

**Mitigación:** Implementar autenticación y autorización en los endpoints sensibles, estableciendo roles y permisos según las responsabilidades de cada usuario.

### Riesgo 3: Validaciones incompletas en las reglas de negocio

Se encontraron DTOs y operaciones que carecen de validaciones suficientes para garantizar la integridad de los datos. Entre los casos identificados se encuentran la ausencia de rangos definidos para los valores de poder y recompensa, la falta de restricciones en `ActualizarCardsPersonajeDto` y la validación insuficiente de valores ENUM.

**Impacto:** Permite ingresar valores fuera de los límites esperados, provocando inconsistencias en los datos y posibles alteraciones de la lógica de negocio.

**Mitigación:** Definir rangos y restricciones para los campos numéricos, validar los valores ENUM y reforzar las validaciones tanto en los DTOs como en la lógica de negocio.

### Riesgo 4: Ausencia de paginación en endpoints de consulta

Se identificaron endpoints que devuelven la totalidad de los registros de una tabla sin implementar mecanismos de paginación. Ante un crecimiento considerable de la base de datos, por ejemplo, más de 500.000 registros, estas consultas podrían consumir grandes cantidades de memoria y recursos de procesamiento.

**Impacto:** Degradación del rendimiento, aumento de los tiempos de respuesta y posibles interrupciones del servicio por sobrecarga de recursos.

**Mitigación:** Implementar paginación en los endpoints de consulta, permitiendo recuperar los registros en bloques mediante parámetros como `page` y `limit`.

### Riesgo 5: Ausencia de límites de uso (Rate Limiting)

La API no cuenta con mecanismos suficientes para limitar la cantidad de solicitudes que un cliente puede realizar durante un intervalo de tiempo determinado. Esto permitiría que un usuario o proceso automatizado ejecute repetidamente un mismo endpoint, generando una carga excesiva sobre el servidor.

**Impacto:** Consumo innecesario de recursos, degradación de los tiempos de respuesta y posible indisponibilidad del servicio ante solicitudes excesivas.

**Mitigación:** Implementar políticas de Rate Limiting para establecer límites de solicitudes por cliente y por intervalo de tiempo, devolviendo respuestas HTTP `429 Too Many Requests` cuando se excedan los límites establecidos.


# Correciones/cambios
### Riesgo 3
| Problema | Cambio | Archivos |
|---|---|---|
| Se aceptaban valores inexistentes en los enums (por ejemplo, `99`) | Se agregó `EnumDataType` a facción y estado | `CrearPersonajeDto`, `ActualizarPersonajeDto`, `CambiarEstadoPersonajeDto` |
| Si se omitía la facción o el estado, se asignaba un valor por defecto o nulo | Los campos ahora son anulables y obligatorios (`Required`). Se ajustó el servicio para usar `.Value` en la facción | Los mismos DTOs y `PersonajeService` |
| Al cambiar el estado con `{}`, el personaje quedaba como Vivo | `Estado` ahora es anulable y obligatorio | `CambiarEstadoPersonajeDto` |
| El poder y el nivel de peligrosidad no tenían un máximo, y al actualizar aceptaban negativos | Poder entre 1 y 10 000; nivel de peligrosidad entre 1 y 10, al crear y actualizar | `CrearCardsPersonajeDto`, `ActualizarCardsPersonajeDto` |
| El poder mínimo y la recompensa de las misiones no tenían un máximo razonable | Rango entre 1 y 1 000 000 | `CrearMisionDto` |
| La fecha de los eventos no tenía rango | Rango entre -100 000 y 100 000, al crear y actualizar | `CrearEventoDto`, `ActualizarEventoDto` |
| La descripción del evento permitía 1000 caracteres, pero la base de datos admite 500 | Se redujo el límite a 500 | `CrearEventoDto`, `ActualizarEventoDto` |
| Al iniciar una misión, los personajes muertos sumaban poder y podían revivir o recibir monedas | Al iniciar, solo participan los personajes con estado Vivo. Si no queda ninguno, se rechaza la operación | `MisionService` |



### Riesgo 5 
**Estado:** Corregido

#### Cambios realizados

Se configuró en `Program.cs` el middleware de Rate Limiting incluido en ASP.NET Core:

- Límite general aplicado a los endpoints de la API.
- Contador independiente por dirección IP.
- Ventana fija de 1 minuto con un máximo de 100 peticiones.
- Sin cola de espera (`QueueLimit = 0`).
- Al superar el límite se responde `429 Too Many Requests`.

#### Pruebas

Se redujo temporalmente el límite a 5 peticiones por minuto y se probó desde Swagger.

| Prueba | Resultado esperado | Resultado obtenido |
|---|---|---|
| Peticiones 1 a 5 en el mismo minuto | Respuesta normal | |
| Petición 6 en el mismo minuto | 429 Too Many Requests | |
| Nueva petición pasado un minuto | Respuesta normal | |

#### Limitaciones

El límite se aplica por IP, por lo que usuarios de una misma red comparten contador y no protege contra ataques distribuidos desde muchas IPs.



**Importante:** El punto 3 de la parte 1 se Ejecutara Despues de aplicar JWT instruido en la Parte 2























