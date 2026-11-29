using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using System.Runtime.CompilerServices;

namespace ProyectoGalacticoWebApi.Models
{
    public class Usuario
    {
        public int id { get; init; }
        public string nombre { get; set; } = string.Empty;
        public string passwordHash { get; set; } = string.Empty;
        public Rol rol { get; set; }

        public ICollection<Personaje> Personajes { get; set; } = new List<Personaje>();
    }
}
