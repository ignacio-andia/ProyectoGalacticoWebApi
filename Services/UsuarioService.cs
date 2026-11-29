using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProyectoGalacticoWebApi.Data;
using ProyectoGalacticoWebApi.Dtos;
using ProyectoGalacticoWebApi.Models;
using ProyectoGalacticoWebApi.Results;
using ProyectoGalacticoWebApi.Services.Interfaces;


namespace ProyectoGalacticoWebApi.Services
{
    public class UsuarioService : IUsuarioService
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Usuario> _hasher;
        private readonly ILogger<UsuarioService> _logger;
        private readonly ITokenService _tokenService;

        public UsuarioService(AppDbContext context, IPasswordHasher<Usuario> hasher, ILogger<UsuarioService> logger, ITokenService tokenService)
        {
            _context = context;
            _hasher = hasher;
            _logger = logger;
            _tokenService = tokenService;
        }

        public async Task<ResultadoOperacion<UsuarioDto>> RegistrarAsync(CrearUsuarioDto dto)
        {
            var nombre = dto.nombre.Trim();

            var existe = await _context.Usuarios.AnyAsync(u => u.nombre == nombre);

            if (existe)
            {
                _logger.LogWarning("Registro rechazado: el nombre de usuario ya existe");

                return ResultadoOperacion<UsuarioDto>.Error(TipoResultado.Conflict, "El nombre de usuario ya está en uso");
            }

            var usuario = new Usuario
            {
                nombre = nombre,
                rol = Rol.Usuario // fijo: el cliente no elige su rol
            };

            // dto.paswordHash trae la contraseña escrita; aqui se convierte en hash
            usuario.passwordHash = _hasher.HashPassword(usuario, dto.paswordHash);

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Usuario registrado. ID: {UsuarioId}", usuario.id);

            return ResultadoOperacion<UsuarioDto>.Exito(new UsuarioDto
            {
                id = usuario.id,
                nombre = usuario.nombre,
                rol = usuario.rol.ToString()
            });
        }

        public async Task<LoginRespuestaDto?> LoginAsync(LoginDto dto)
        {
            var nombre = dto.nombre.Trim();
            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.nombre == nombre);
            
            if (usuario is null)
            {
                _logger.LogWarning("Inicio de sesion fallido");
                return null;
            }

            var verificacion = _hasher.VerifyHashedPassword(usuario, usuario.passwordHash, dto.password); //caomparar contraseña

            if(verificacion == PasswordVerificationResult.Failed) // verificar si esat correcto
            {
                _logger.LogWarning("Inicio de sesion fallido. ID: {UsuarioId}", usuario.id);
                return null;
            }

            _logger.LogInformation("Inicio de sesion correcto. ID: {UsuarioId}", usuario.id);
            return _tokenService.crearToken(usuario); // fabricar token

        }



    }
}
