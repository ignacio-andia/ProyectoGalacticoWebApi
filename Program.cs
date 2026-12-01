using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using ProyectoGalacticoWebApi.Data;
using ProyectoGalacticoWebApi.Models;
using ProyectoGalacticoWebApi.Services;
using ProyectoGalacticoWebApi.Services.Interfaces;
using ProyectoGalacticoWebApi.Middlewares;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;



var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((contexto, configuracion) => configuracion.ReadFrom.Configuration(contexto.Configuration).Enrich.FromLogContext());

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexion DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 36))));

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Catalogo Galactico API",
        Version = "v1",
        Description = """
        # Catalogo Galactico

        API REST desarrollada con ASP.NET Core Web API para administrar
        personajes, cards, eventos y misiones del universo Star Wars.

        ## Funcionalidades principales

        - **Personajes:** registro, consulta, actualizacion y gestion de estados.
        - **Cards:** administracion de poderes, habilidades y equipamiento.
        - **Eventos:** gestion de participantes, enfrentamientos y resultados.
        - **Misiones:** creacion, asignacion de participantes y ejecucion de misiones.
        - **Credenciales:** almacenamiento seguro mediante hash y cifrado de datos.

        ## Almacenamiento y seguridad

        - Persistencia de datos mediante MySQL y Entity Framework Core.
        - Contraseñas y codigos de acceso protegidos mediante hash.
        - Informacion sensible protegida mediante cifrado AES-GCM.
        - Validaciones y respuestas HTTP para las operaciones de la API.

        ## Documentacion

        Selecciona cualquiera de las operaciones disponibles para consultar
        sus parametros, requisitos, descripciones y respuestas HTTP.
        """
    });

    options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pega solo el token, sin escribir Bearer"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = []
    });

});

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<IPersonajeService, PersonajeService>();
builder.Services.AddScoped<ICardsPersonajeService, CardsPersonajeService>();
builder.Services.AddScoped<IEventoService, EventoService>();
builder.Services.AddScoped<IMisionService, MisionService>();
builder.Services.AddScoped<IPasswordHasher<CredencialPersonaje>, PasswordHasher<CredencialPersonaje>>();
builder.Services.AddScoped<ICredencialService, CredencialService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddSingleton<ICifradoService, CifradoService>();


builder.Services.AddRateLimiter( options => // Riesgo 5
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "Desconocido";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "Desconocido";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 100, // limite de peticiones (noramlamte serian mas, pero por ahora mantedremos 5 para pruebas en swager y postman)
            Window = TimeSpan.FromMinutes(1), // cada minuto
            QueueLimit = 0  // sin fila de espera: Rechazada de inmediato
        });
    });
});

// -- JWT
var jwtClave = builder.Configuration["Jwt:Clave"]
    ?? throw new InvalidOperationException("Falta el secreto Jwt:Clave");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Emisor"],

            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audiencia"],

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwtClave))
        };
    });

builder.Services.AddAuthorization();

// --

var origenesPermitidos = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("OrigenesConfigurados", policy =>
        policy.WithOrigins(origenesPermitidos)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorGlobalExcepciones>();

// -- Docker y Render
builder.Services.AddHealthChecks();

var saltosProxy = builder.Configuration.GetValue<int>("Proxy:Saltos");

if (saltosProxy > 0)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = saltosProxy;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (saltosProxy > 0)
{
    app.UseForwardedHeaders(); // recupera la IP real del cliente
}

try
{
    if (app.Configuration.GetValue<bool>("BaseDatos:MigrarAlIniciar"))
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    await SembradorAdmin.SembrarAsync(app.Services);
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "No se pudo preparar la base de datos. La API continua sin ella");
}

app.UseHealthChecks("/health"); // responde antes de los logs y los limites

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Catalogo Galactico API v1");
    });
}

app.UseMiddleware<ContextoPeticionMiddleware>();
app.UseExceptionHandler();                       // atrapa los errores

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("OrigenesConfigurados");
app.UseRateLimiter(); // Riesgo 5
app.UseAuthentication(); //quien eres?
app.UseAuthorization();
app.MapControllers();

app.Run();


//FIN DEL DESARROLO