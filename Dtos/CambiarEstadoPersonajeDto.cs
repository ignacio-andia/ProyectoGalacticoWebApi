using System.ComponentModel.DataAnnotations;
using ProyectoGalacticoWebApi.Models;

namespace ProyectoGalacticoWebApi.Dtos
{
    public class CambiarEstadoPersonajeDto
    {
        [Required, EnumDataType(typeof(EstadoPersonaje))] // Risgo 3
        public EstadoPersonaje? Estado { get; set; }
    }
}