
namespace ClinicaAPI.DataTransferObjects
{
    /// <summary>
    /// Contains the information returned after a successful login.
    /// </summary>
    public class LoginResponse
    {
        // Unique identifier of the authenticated user.
        public int UsuarioId { get; set; }

        // Username of the authenticated user.
        public string NombreUsuario { get; set; } = string.Empty;

        // Role assigned to the authenticated user.
        public string Rol { get; set; } = string.Empty;

        // JWT used to authenticate future requests.
        public string Token { get; set; } = string.Empty;

        // Date and time when the token expires.
        public DateTime ExpiraEn { get; set; }

        // Message describing the login result.
        public string Mensaje { get; set; } = string.Empty;
    }
}
