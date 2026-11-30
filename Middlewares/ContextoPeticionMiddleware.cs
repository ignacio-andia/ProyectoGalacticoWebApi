using Serilog.Context;
using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ProyectoGalacticoWebApi.Middlewares;

public class ContextoPeticionMiddleware
{
    private const string CabeceraCorrelacion = "X-Correlation-Id";

    private readonly RequestDelegate _next;
    private readonly ILogger<ContextoPeticionMiddleware> _logger;

    public ContextoPeticionMiddleware(RequestDelegate next, ILogger<ContextoPeticionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // 1. Preparar los datos de la peticion
        var correlationId = Guid.NewGuid().ToString("N");
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
        var agente = Limpiar(context.Request.Headers.UserAgent.ToString(), 200);
        var huella = CalcularHuella(ip, agente);

        context.Items["CorrelationId"] = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CabeceraCorrelacion] = correlationId;
            return Task.CompletedTask;
        });

        // 2. Pegar esos datos a todos los logs de esta peticion
        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("ClientIp", ip))
        using (LogContext.PushProperty("UserAgent", agente))
        using (LogContext.PushProperty("Huella", huella))
        {
            var cronometro = Stopwatch.StartNew();

            try
            {
                // 3. Dejar que la peticion siga su camino
                await _next(context);
            }
            finally
            {
                // 4. Anotar como termino
                cronometro.Stop();
                RegistrarResultado(context, cronometro.ElapsedMilliseconds);
            }
        }
    }

    private void RegistrarResultado(HttpContext context, long duracionMs)
    {
        var metodo = context.Request.Method;
        var ruta = context.Request.Path.ToString();
        var estado = context.Response.StatusCode;
        var usuarioId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonimo";
        var rol = context.User.FindFirstValue(ClaimTypes.Role) ?? "ninguno";

        if (estado == StatusCodes.Status403Forbidden)
        {
            _logger.LogWarning("Acceso denegado (403) al recurso {Metodo} {Ruta}. Usuario: {UsuarioId}, rol: {Rol}",
                metodo, ruta, usuarioId, rol);
        }

        var nivel = estado switch
        {
            >= 500 => LogLevel.Error,
            401 or 403 or 429 => LogLevel.Warning,
            _ => LogLevel.Information
        };

        _logger.Log(nivel, "HTTP {Metodo} {Ruta} respondio {StatusCode} en {DuracionMs} ms. Usuario: {UsuarioId}, rol: {Rol}",
            metodo, ruta, estado, duracionMs, usuarioId, rol);
    }

    private static string Limpiar(string valor, int maximo)
    {
        var limpio = new string(valor.Where(c => !char.IsControl(c)).ToArray());

        return limpio.Length > maximo ? limpio[..maximo] : limpio;
    }

    private static string CalcularHuella(string ip, string agente)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{ip}|{agente}"));

        return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
    }
}