using Microsoft.AspNetCore.Mvc;
using ProyectoGalacticoWebApi.Dtos;
using ProyectoGalacticoWebApi.Results;
using ProyectoGalacticoWebApi.Services.Interfaces;
using Microsoft.AspNetCore.RateLimiting;

namespace ProyectoGalacticoWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public UsuarioController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        private IActionResult ManejarResultado<T>(ResultadoOperacion<T> resultado)
        {
            return resultado.Tipo switch
            {
                TipoResultado.NotFound => NotFound(resultado.Mensaje),
                TipoResultado.Conflict => Conflict(resultado.Mensaje),
                TipoResultado.BadRequest => BadRequest(resultado.Mensaje),
                _ => Ok(resultado.Datos)
            };
        }

        [HttpPost("registro")]
        [EndpointSummary("Registrar un nuevo usuario")]
        [EndpointDescription("""
        Crea una cuenta de usuario.

        DATOS DE LA SOLICITUD:
        - nombre: nombre de usuario, unico.
        - paswordHash: contraseña escrita por el usuario; se guarda como hash.

        FUNCIONAMIENTO:
        - Comprueba que el nombre no este en uso.
        - Asigna siempre el rol Usuario.
        - Devuelve los datos de la cuenta, sin el hash.

        RESPUESTAS:
        - 201 Created: usuario creado correctamente.
        - 400 Bad Request: los datos enviados no son validos.
        - 409 Conflict: el nombre de usuario ya existe.
        """)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Registrar(CrearUsuarioDto dto)
        {
            var resultado = await _usuarioService.RegistrarAsync(dto);

            if (resultado.Tipo != TipoResultado.Success)
            {
                return ManejarResultado(resultado);
            }

            return StatusCode(StatusCodes.Status201Created, resultado.Datos);
        }

        [EnableRateLimiting("login")]
        [HttpPost("login")]
        [EndpointSummary("Iniciar sesion")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var respuesta = await _usuarioService.LoginAsync(dto);

            if (respuesta is null)
            {
                return Unauthorized("Nombre de usuario o contraseña incorrectos");
            }

            return Ok(respuesta);
        }

    }
}