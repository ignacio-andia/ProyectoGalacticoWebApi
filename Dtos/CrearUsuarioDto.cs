using ProyectoGalacticoWebApi.Models;

namespace ProyectoGalacticoWebApi.Dtos
{
    public class CrearUsuarioDto
    {
        public string nombre { get; set; } = string.Empty;
        public string paswordHash { get; set; } = string.Empty;
        public Rol rol { get; set; }
    }
}
