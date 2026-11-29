using System.ComponentModel.DataAnnotations;

namespace ProyectoGalacticoWebApi.Dtos
{
    public class CrearEventoDto
    {
        [Required]
        [StringLength(70)]
        public string Nombre { get; set; } = string.Empty;
        [Range(-100_000, 100_000)] // riesgo 3
        public int Fecha { get; set; }
        [Required]
        [StringLength(150)]
        public string Ubicacion { get; set; } = string.Empty;
        [StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;
    }
}
