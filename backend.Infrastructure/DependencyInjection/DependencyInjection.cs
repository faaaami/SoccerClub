using backend.Application.Interfaces.Services;
using backend.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using backend.Application.Interfaces.Repositories;
using backend.Infrastructure.Repositories;


namespace backend.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IEmailVerificationTokenRepository, EmailVerificationTokenRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IGroundRepository, GroundRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        return services;
    }
}
