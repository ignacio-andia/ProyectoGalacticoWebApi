using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProyectoGalacticoWebApi.Models;

namespace ProyectoGalacticoWebApi.Data
{
    public class SembradorAdmin
    {

        public static async Task SembrarAsync(IServiceProvider servicios)
        {
            using var scope = servicios.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            if (await context.Usuarios.AnyAsync(u => u.rol == Rol.Admin))
                return;

            var nombre = config["Admin:NombreUsuario"];
            var password = config["Admin:Password"];

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(password))
                return;

            // Evita chocar con un usuario común que ya tenga ese nombre
            if (await context.Usuarios.AnyAsync(u => u.nombre == nombre))
                return;

            var admin = new Usuario { nombre = nombre, rol = Rol.Admin };
            admin.passwordHash = hasher.HashPassword(admin, password);

            context.Usuarios.Add(admin);
            await context.SaveChangesAsync();

        }

    }
}
