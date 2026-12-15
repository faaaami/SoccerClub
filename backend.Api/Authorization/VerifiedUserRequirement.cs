using Microsoft.AspNetCore.Authorization;

namespace backend.Api.Authorization;

// Requires the user to have verified their email. Checked against the database, not the token.
public class VerifiedUserRequirement : IAuthorizationRequirement;
