using ProyectoGalacticoWebApi.Dtos;
namespace ProyectoGalacticoWebApi.Services.Interfaces
{
    public interface IPersonajeService
    {
        Task<IEnumerable<PersonajeDto>> ListarPersonajesAsync();
        Task<PersonajeDto?> ObtenerPersonajePorIdAsync(int Id);
        Task<PersonajeDto> CrearPersonajeAsync(CrearPersonajeDto dto, int usuarioId);
        Task<bool> ActualizarPersonajeAsync(int Id, ActualizarPersonajeDto Dto);
        Task<bool> EliminarPersonajeAsync(int Id);
        Task<bool> CambiarEstadoAsync(int id, CambiarEstadoPersonajeDto dto);


    }
}
