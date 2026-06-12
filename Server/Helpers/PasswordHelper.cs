using System;

namespace Server.Helpers
{
    public static class PasswordHelper
    {
        /// <summary>
        /// Hashes a plaintext password using BCrypt.
        /// Ensure BCrypt.Net-Next is installed via NuGet.
        /// </summary>
        public static string HashPassword(string password)
        {
            // The factor 10 matches the Node.js bcrypt implementation used in the MERN backend.
            return BCrypt.Net.BCrypt.HashPassword(password, 10);
        }

        /// <summary>
        /// Verifies a plaintext password against a hashed password.
        /// </summary>
        public static bool VerifyPassword(string password, string hashedPassword)
        {
            return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
        }
    }
}
