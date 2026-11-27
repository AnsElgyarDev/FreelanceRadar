using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;

namespace FreelanceRadar.Helpers;

public static class CurrentUserExtensions
{
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
        => Guid.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out userId);

    public static Task<bool> IsActiveUserAsync(this AppDbContext db, Guid userId)
        => db.Users.AnyAsync(u => u.Id == userId && u.AccountStatus == Models.AccountStatus.Active);
}
