using System.ServiceModel;
using System.ServiceModel.Web;
using Server.Models;

namespace Server.Helpers
{
    public static class AuthValidator
    {
        /// <summary>
        /// Validates the JWT Bearer token from the incoming WCF WebOperationContext headers.
        /// Throws a FaultException if missing or invalid, mimicking Express middleware.
        /// </summary>
        public static string ValidateAndGetUserId()
        {
            var context = OperationContext.Current;
            if (context == null) 
            {
                throw new FaultException("Authentication required. OperationContext is missing.");
            }

            var tokenIdx = context.IncomingMessageHeaders.FindHeader("Authorization", "ns");
            if (tokenIdx < 0)
            {
                throw new FaultException("Authentication required. Please sign in.");
            }

            var tokenStr = context.IncomingMessageHeaders.GetHeader<string>(tokenIdx);
            
            // Allow Bearer prefix if it exists, otherwise just take the token
            var token = tokenStr.StartsWith("Bearer ") ? tokenStr.Substring("Bearer ".Length).Trim() : tokenStr.Trim();
            
            var principal = JwtHelper.ValidateToken(token);

            if (principal == null)
            {
                throw new FaultException("Session expired or invalid. Please log in again.");
            }

            var idClaim = principal.FindFirst("id");
            if (idClaim == null)
            {
                throw new FaultException("Invalid token payload.");
            }

            return idClaim.Value;
        }

        /// <summary>
        /// Ensures the user has one of the allowed roles, mimicking Express 'isAuthorized'.
        /// </summary>
        public static void AuthorizeRole(User user, params string[] allowedRoles)
        {
            if (user == null)
            {
                throw new FaultException("Authentication required.");
            }

            bool isAuthorized = false;
            foreach (var role in allowedRoles)
            {
                if (string.Equals(user.Role, role, System.StringComparison.OrdinalIgnoreCase))
                {
                    isAuthorized = true;
                    break;
                }
            }

            if (!isAuthorized)
            {
                throw new FaultException($"Role {user.Role} is not authorized to access this resource.");
            }
        }
    }
}
