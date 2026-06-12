using System;
using System.Text.RegularExpressions;

namespace Server.Helpers
{
    public static class ValidationHelper
    {
        public static bool IsValidEmailFormat(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                return Regex.IsMatch(email,
                    @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                    RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(250));
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
        }

        public static string NormalizeEmail(string email)
        {
            return email?.Trim().ToLowerInvariant();
        }
    }
}
