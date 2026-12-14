using System.Security.Claims;
namespace BookUs.Security;

public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Staff = "Staff";
    public const string LegacyStaff = "OrderStaff";
    public const string Moderator = "Moderator";
    public const string Admin = "Admin";
    public static readonly string[] All = [Customer, Staff, Moderator, Admin];
}
public static class AppPolicies
{
    public const string Catalog = "Catalog.Manage";
    public const string Accounts = "Account.AssignRoles";
    public const string Orders = "Order.Process";
    public const string Moderation = "Report.ReadQueue";
    public static string UserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();
}

