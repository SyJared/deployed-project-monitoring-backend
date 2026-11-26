using System.Globalization;
using System.Security.Claims;

namespace Security;

public static class UserClaimsExtensions
{
    /// <summary>
    /// The id of the signed-in user, taken from the validated token ("sub").
    /// Returns null if there is no usable id, so callers must treat null as "not signed in".
    /// </summary>
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirst("sub")?.Value
               ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }
}