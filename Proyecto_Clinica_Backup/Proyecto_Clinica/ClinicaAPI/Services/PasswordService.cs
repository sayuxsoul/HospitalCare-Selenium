
namespace ClinicaAPI.Services
{
    /// <summary>
    /// Handles secure password hashing and verification.
    /// </summary>
    public class PasswordService
    {
        // Generates a BCrypt hash from a plain-text password.
        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        // Checks whether a password matches its stored BCrypt hash.
        public bool VerifyPassword(string password, string passwordHash)
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
    }
}
