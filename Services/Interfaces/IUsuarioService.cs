using ProyectoGalacticoWebApi.Dtos;
using ProyectoGalacticoWebApi.Results;

namespace ProyectoGalacticoWebApi.Services.Interfaces
{
    public interface IUsuarioService
    {
        Task<ResultadoOperacion<UsuarioDto>> RegistrarAsync(CrearUsuarioDto dto);
        Task<LoginRespuestaDto?> LoginAsync(LoginDto dto);
    }
}
