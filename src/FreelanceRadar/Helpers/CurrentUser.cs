using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;

namespace FreelanceRadar.Helpers;

public static class CurrentUserExtensions
{
    // Reads the user id from the JWT (same claim the template's /users/me uses).
    // The id ALWAYS comes from the token, never from the URL or the body.
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
        => Guid.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out userId);

    // A token can outlive its account (deleted or deactivated user): check before writing anything.
    public static Task<bool> IsActiveUserAsync(this AppDbContext db, Guid userId)
        => db.Users.AnyAsync(u => u.Id == userId && u.IsActive);
}
