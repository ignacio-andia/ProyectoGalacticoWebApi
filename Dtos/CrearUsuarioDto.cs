using ProyectoGalacticoWebApi.Models;
using System.ComponentModel.DataAnnotations;

namespace ProyectoGalacticoWebApi.Dtos
{
    public class CrearUsuarioDto
    {
        [Required]
        [StringLength(50)]
        public string nombre { get; set; } = string.Empty;
        [Required]
        [StringLength(70, MinimumLength = 8)]
        public string paswordHash { get; set; } = string.Empty;
    }
}
