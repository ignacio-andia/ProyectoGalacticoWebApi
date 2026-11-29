using Microsoft.AspNetCore.Antiforgery;
using System.ComponentModel.DataAnnotations;

namespace ProyectoGalacticoWebApi.Dtos
{
    public class LoginDto
    {
        [Required]
        [StringLength(50)]
        public string nombre { get; set; } = string.Empty;
        [Required]
        [StringLength(50)]
        public string password { get; set; } = string.Empty;
        
    }
}
