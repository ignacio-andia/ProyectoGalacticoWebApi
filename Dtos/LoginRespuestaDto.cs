namespace ProyectoGalacticoWebApi.Dtos
{
    public class LoginRespuestaDto
    {
        public string token { get; set; } = string.Empty;
        public DateTime expira { get; set; }
    }
}
