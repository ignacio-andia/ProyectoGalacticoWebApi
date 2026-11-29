using ProyectoGalacticoWebApi.Dtos;
using ProyectoGalacticoWebApi.Models;

namespace ProyectoGalacticoWebApi.Services.Interfaces
{
    public interface ITokenService
    {
        LoginRespuestaDto crearToken(Usuario usuario);
    }
}
