using backend.Application.Interfaces.Services;
using backend.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using backend.Application.Interfaces.Repositories;
using backend.Infrastructure.Repositories;
using backend.Infrastructure.Persistence;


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
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IGroundRepository, GroundRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
        services.AddScoped<IAdminGroundRepository, AdminGroundRepository>();
        services.AddScoped<IAdminBlockedSlotRepository, AdminBlockedSlotRepository>();
        services.AddScoped<IAdminUserRepository, AdminUserRepository>();
        return services;
    }
}
