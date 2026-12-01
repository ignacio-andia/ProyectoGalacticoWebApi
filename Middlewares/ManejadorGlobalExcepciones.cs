using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace ProyectoGalacticoWebApi.Middlewares;

public class ManejadorGlobalExcepciones : IExceptionHandler
{
    private const int ClienteCerroPeticion = 499;

    private readonly ILogger<ManejadorGlobalExcepciones> _logger;
    private readonly IProblemDetailsService _problemas;

    public ManejadorGlobalExcepciones(ILogger<ManejadorGlobalExcepciones> logger, IProblemDetailsService problemas)
    {
        _logger = logger;
        _problemas = problemas;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var metodo = context.Request.Method;
        var ruta = context.Request.Path.ToString();

        // 1. El cliente se fue antes de recibir la respuesta
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Peticion cancelada por el cliente en {Metodo} {Ruta}", metodo, ruta);
            context.Response.StatusCode = ClienteCerroPeticion;
            return true;
        }

        // 2. Decidir que codigo responder
        var (estado, titulo) = Clasificar(exception);


        // 3. Guardar el detalle completo en el log
        if (estado >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Error {Estado} en {Metodo} {Ruta}", estado, metodo, ruta);
        }
        else
        {
            _logger.LogWarning(exception, "Conflicto al guardar en {Metodo} {Ruta}", metodo, ruta);
        }

        // 4. Responder al cliente sin detalles internos
        var problema = new ProblemDetails
        {
            Status = estado,
            Title = titulo,
            Instance = ruta
        };
        problema.Extensions["correlationId"] = context.Items["CorrelationId"]?.ToString();

        context.Response.StatusCode = estado;

        var escrito = await _problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problema
        });

        if (!escrito)
        {
            await context.Response.WriteAsJsonAsync(problema, options: null,
                contentType: "application/problem+json", cancellationToken: cancellationToken);
        }

        return true;
    }

    private static (int Estado, string Titulo) Clasificar(Exception exception) => exception switch
    {
        DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict, "El registro fue modificado por otra persona; vuelve a cargarlo"),

        DbUpdateException { InnerException: MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } } =>
            (StatusCodes.Status409Conflict, "Ya existe un registro con esos datos"),

        DbUpdateException { InnerException: MySqlException { ErrorCode: MySqlErrorCode.RowIsReferenced2 or MySqlErrorCode.NoReferencedRow2 } } =>
            (StatusCodes.Status409Conflict, "El registro esta relacionado con otros datos"),

        _ when SinConexionALaBase(exception) =>
    (StatusCodes.Status503ServiceUnavailable, "La base de datos no esta disponible"),

        _ => (StatusCodes.Status500InternalServerError, "Ocurrio un error interno")
    };

    // EF Core envuelve el error de MySQL en otras excepciones: hay que revisar toda la cadena
    private static bool SinConexionALaBase(Exception? exception)
    {
        while (exception is not null)
        {
            if (exception is MySqlException { ErrorCode: MySqlErrorCode.UnableToConnectToHost })
            {
                return true;
            }
            exception = exception.InnerException;
        }
        return false;
    }

}