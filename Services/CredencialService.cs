using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProyectoGalacticoWebApi.Data;
using ProyectoGalacticoWebApi.Dtos;
using ProyectoGalacticoWebApi.Models;
using ProyectoGalacticoWebApi.Results;
using ProyectoGalacticoWebApi.Services.Interfaces;

namespace ProyectoGalacticoWebApi.Services
{
    public class CredencialService : ICredencialService
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<CredencialPersonaje> _hasher;
        private readonly ICifradoService _cifradoService;
        private readonly ILogger<CredencialService> _logger;

        public CredencialService(AppDbContext context, IPasswordHasher<CredencialPersonaje> hasher, ICifradoService cifradoService, ILogger<CredencialService> logger)
        {
            _context = context;
            _hasher = hasher;
            _cifradoService = cifradoService;
            _logger = logger;
        }

        public async Task<ResultadoOperacion<CredencialPersonajeDto>> CrearCredencialAsync(int personajeId, CrearCredencialDto dto, int usuarioId, bool esAdmin)
        {
            var personaje = await _context.Personajes.FirstOrDefaultAsync(p => p.Id == personajeId);

            if (personaje is null)
            {
                return ResultadoOperacion<CredencialPersonajeDto>.Error(TipoResultado.NotFound, "El personaje no existe");
            }

            if (!PuedeAcceder(personaje, usuarioId, esAdmin))
            {
                _logger.LogWarning("Auditoria: usuario {UsuarioId} intento CREAR la credencial del personaje {PersonajeId}, que pertenece al usuario {DuenoId}", usuarioId, personajeId, personaje.UsuarioId);

                return ResultadoOperacion<CredencialPersonajeDto>.Error(TipoResultado.Forbidden, "No tienes permiso sobre este personaje");
            }

            var yaTieneCredencial = await _context.CredencialesPersonajes.AnyAsync(c => c.PersonajeId == personajeId);

            if (yaTieneCredencial)
            {
                return ResultadoOperacion<CredencialPersonajeDto>.Error(TipoResultado.Conflict, "El personaje ya tiene una credencial");
            }

            var credencial = new CredencialPersonaje
            {
                PersonajeId = personajeId,
                CanalDeComunicacion = _cifradoService.Cifrar(dto.CanalDeComunicacion)
            };

            credencial.CodigoAccesoHash = _hasher.HashPassword(credencial, dto.CodigoAcceso);

            _context.CredencialesPersonajes.Add(credencial);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Auditoria: usuario {UsuarioId} CREO la credencial {CredencialId} del personaje {PersonajeId}. Acceso como admin a personaje ajeno: {AccesoAdmin}", usuarioId, credencial.Id, personajeId, personaje.UsuarioId != usuarioId);

            var credencialDto = new CredencialPersonajeDto
            {
                Id = credencial.Id,
                PersonajeId = credencial.PersonajeId,
                CanalDeComunicacion = dto.CanalDeComunicacion
            };

            return ResultadoOperacion<CredencialPersonajeDto>.Exito(credencialDto);
        }

        public async Task<ResultadoOperacion<CredencialPersonajeDto>> ObtenerCredencialAsync(int personajeId, int usuarioId, bool esAdmin)
        {
            var personaje = await _context.Personajes.AsNoTracking().FirstOrDefaultAsync(p => p.Id == personajeId);

            if (personaje is null)
            {
                return ResultadoOperacion<CredencialPersonajeDto>.Error(TipoResultado.NotFound, "El personaje no existe");
            }

            if (!PuedeAcceder(personaje, usuarioId, esAdmin))
            {
                _logger.LogWarning("Auditoria: usuario {UsuarioId} intento CONSULTAR la credencial del personaje {PersonajeId}, que pertenece al usuario {DuenoId}", usuarioId, personajeId, personaje.UsuarioId);

                return ResultadoOperacion<CredencialPersonajeDto>.Error(TipoResultado.Forbidden, "No tienes permiso sobre este personaje");
            }

            var credencial = await _context.CredencialesPersonajes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.PersonajeId == personajeId);

            if (credencial is null)
            {
                return ResultadoOperacion<CredencialPersonajeDto>.Error(TipoResultado.NotFound, "El personaje no tiene credenciales");
            }

            var credencialDto = new CredencialPersonajeDto
            {
                Id = credencial.Id,
                PersonajeId = credencial.PersonajeId,
                CanalDeComunicacion = _cifradoService.Descifrar(credencial.CanalDeComunicacion)
            };

            _logger.LogInformation("Auditoria: usuario {UsuarioId} CONSULTO la credencial {CredencialId} del personaje {PersonajeId}. Acceso como admin a personaje ajeno: {AccesoAdmin}", usuarioId, credencial.Id, personajeId, personaje.UsuarioId != usuarioId);

            return ResultadoOperacion<CredencialPersonajeDto>.Exito(credencialDto);
        }

        private static bool PuedeAcceder(Personaje personaje, int usuarioId, bool esAdmin)
        {
            return esAdmin || personaje.UsuarioId == usuarioId;
        }
    }
}