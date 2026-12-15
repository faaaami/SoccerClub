using System.Security.Claims;
using backend.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace backend.Api.Authorization;

public class VerifiedUserHandler : AuthorizationHandler<VerifiedUserRequirement>
{
    private readonly IUserRepository _users;

    public VerifiedUserHandler(IUserRepository users)
    {
        _users = users;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        VerifiedUserRequirement requirement)
    {
        var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return;
        }

        // Read the current state from the database so a verification or deactivation takes effect immediately.
        var user = await _users.GetByIdAsync(userId);
        if (user is not null && user.IsEmailVerified && user.IsActive)
        {
            context.Succeed(requirement);
        }
    }
}
