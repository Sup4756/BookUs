using System.Security.Claims;
using BookUs.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Services;

public static class AccountAuth
{
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static async Task SignInAsync(HttpContext context, AppUser user, bool rememberMe = false)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = rememberMe });
    }

    public static string LandingUrl(IUrlHelper url, string? returnUrl, bool isAdmin)
    {
        if (isAdmin) return "/Admin/Index";
        if (!string.IsNullOrWhiteSpace(returnUrl) && url.IsLocalUrl(returnUrl)
            && !returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
            && !returnUrl.StartsWith("/Account", StringComparison.OrdinalIgnoreCase))
            return returnUrl;
        return "/";
    }
}

