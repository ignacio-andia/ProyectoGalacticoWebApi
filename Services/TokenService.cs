using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using ProyectoGalacticoWebApi.Dtos;
using ProyectoGalacticoWebApi.Models;
using ProyectoGalacticoWebApi.Services.Interfaces;

namespace ProyectoGalacticoWebApi.Services
{
    public class TokenService :ITokenService
    {
        private readonly IConfiguration _configuration; //lee appsetting y User secrets

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public LoginRespuestaDto crearToken(Usuario usuario)
        {
            var Claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.id.ToString()), //saber si es dueño de un personaje
                new Claim(ClaimTypes.Name, usuario.nombre), // mostrar o Registrar quien es
                new Claim(ClaimTypes.Role, usuario.rol.ToString()) // para auotrizar
            };

            var claveBase64 = _configuration["Jwt:clave"] ?? throw new InvalidOperationException("Falta el secreto Jwt:Clave");
            var clave = new SymmetricSecurityKey(Convert.FromBase64String(claveBase64));
            var firma = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256);

            var expira = DateTime.UtcNow.AddMinutes(_configuration.GetValue<int>("Jwt:DuracionMinutos"));

            var token = new JwtSecurityToken(

                issuer: _configuration["JwtSegmentType:Emisor"], // quien lo creo
                audience: _configuration["Jwt:Audiencia"], // para quien es?
                claims: Claims, // que dice del usuario?
                expires: expira, // Hasta cuando?
                signingCredentials: firma // la firma
                );

            return new LoginRespuestaDto
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                expira = expira
            };
          
        }



    }
}
