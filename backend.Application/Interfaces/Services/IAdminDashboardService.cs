using backend.Application.DTOs.Admin;

namespace backend.Application.Interfaces.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardResponse> GetDashboardAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
}