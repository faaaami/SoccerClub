using backend.Application.Interfaces.Services;

namespace backend.Infrastructure.Services;

public class PasswordHasher:IPasswordHasher
{
    public string Hash(string password)=> BCrypt.Net.BCrypt.HashPassword(password);
    public bool Verify(string password, string passwordHash) =>
        BCrypt.Net.BCrypt.Verify(password, passwordHash);
    
    
    
}