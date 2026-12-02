
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ClinicaAPI.Data;
using ClinicaAPI.Services;
using ClinicaAPI.DataTransferObjects;

namespace ClinicaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly PasswordService _passwordService;
        private readonly IConfiguration _configuration;

        public AuthController(
            AppDbContext context,
            PasswordService passwordService,
            IConfiguration configuration)
        {
            _context = context;
            _passwordService = passwordService;
            _configuration = configuration;
        }

        /// <summary>
        /// Validates credentials and generates a JWT for the authenticated user.
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] ClinicaAPI.DataTransferObjects.LoginRequest request)
        {
            // Validate the received credentials.
            if (string.IsNullOrWhiteSpace(request.NombreUsuario) ||
                string.IsNullOrWhiteSpace(request.Contrasena))
            {
                return BadRequest(new
                {
                    mensaje = "Debes completar el usuario y la contraseña."
                });
            }

            // Search for the user and load their assigned role.
            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(u =>
                    u.NombreUsuario == request.NombreUsuario);

            // Reject users that do not exist or are inactive.
            if (usuario == null || !usuario.Activo)
            {
                return Unauthorized(new
                {
                    mensaje = "Usuario o contraseña incorrectos."
                });
            }

            // Ensure the stored value is a valid BCrypt hash.
            if (string.IsNullOrWhiteSpace(usuario.HashContrasena) ||
                !usuario.HashContrasena.StartsWith("$2") ||
                usuario.HashContrasena.Length < 59)
            {
                return Unauthorized(new
                {
                    mensaje = "La cuenta no tiene una contraseña configurada correctamente."
                });
            }

            // Verify the submitted password against the stored hash.
            bool passwordIsValid = _passwordService.VerifyPassword(
                request.Contrasena,
                usuario.HashContrasena
            );

            if (!passwordIsValid)
            {
                return Unauthorized(new
                {
                    mensaje = "Usuario o contraseña incorrectos."
                });
            }

            // Read the JWT configuration from User Secrets.
            var jwtKey = _configuration["Jwt:Key"];
            var jwtIssuer = _configuration["Jwt:Issuer"];
            var jwtAudience = _configuration["Jwt:Audience"];

            if (string.IsNullOrWhiteSpace(jwtKey) ||
                string.IsNullOrWhiteSpace(jwtIssuer) ||
                string.IsNullOrWhiteSpace(jwtAudience))
            {
                return StatusCode(500, new
                {
                    mensaje = "La configuración JWT está incompleta."
                });
            }

            // Define the information included in the token.
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
                new Claim(ClaimTypes.Name, usuario.NombreUsuario),
                new Claim(ClaimTypes.Role, usuario.Rol.Nombre)
            };

            // Create the signing key and credentials.
            var securityKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            );

            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256
            );

            // Set the token expiration time to one hour.
            var expiration = DateTime.UtcNow.AddHours(1);

            // Create the JWT.
            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expiration,
                signingCredentials: credentials
            );

            // Convert the JWT into a string.
            var tokenString = new JwtSecurityTokenHandler()
                .WriteToken(token);

            // Return the account information and generated token.
            var response = new LoginResponse
            {
                UsuarioId = usuario.UsuarioId,
                NombreUsuario = usuario.NombreUsuario,
                Rol = usuario.Rol.Nombre,
                Token = tokenString,
                ExpiraEn = expiration,
                Mensaje = "Inicio de sesión correcto."
            };

            return Ok(response);
        }
    }
}
