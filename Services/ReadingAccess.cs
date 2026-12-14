using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace BookUs.Services;

public static class ReadingAccess
{
    // Module 1 must map its real account key to this trusted server claim.
    public static string? UserId(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
        ? user.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 and <= 450 } id ? id : null : null;
}
public sealed class ReadingMemberAttribute : Attribute, IAsyncPageFilter
{
    public bool Admin { get; set; }
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;
    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        if (ReadingAccess.UserId(context.HttpContext.User) == null)
        {
            context.Result = new ChallengeResult();
            return;
        }
        if (Admin && !context.HttpContext.User.IsInRole("Admin")) { context.Result = new ForbidResult(); return; }
        await next();
    }
}
