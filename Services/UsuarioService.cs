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

        public UsuarioService(AppDbContext context, IPasswordHasher<Usuario> hasher, ILogger<UsuarioService> logger)
        {
            _context = context;
            _hasher = hasher;
            _logger = logger;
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
    }
}
