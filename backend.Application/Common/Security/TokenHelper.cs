using System.Security.Cryptography;
using System.Text;

namespace backend.Application.Common.Security;

public static class TokenHelper
{
    // Random token that is sent to the user by email.
    public static string GenerateToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    // Only this hash is stored in the database.
    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
