
namespace ClinicaAPI.DataTransferObjects
{
    /// <summary>
    /// Stores the username and password received during login.
    /// </summary>
    public class LoginRequest
    {
        // Username entered by the user.
        public string NombreUsuario { get; set; } = string.Empty;

        // Plain-text password submitted for verification.
        public string Contrasena { get; set; } = string.Empty;
    }
}
