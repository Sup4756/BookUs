using BookUs.Backend.Contracts;
using System.ComponentModel.DataAnnotations;
using System.Data;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Backend.Controllers;

[ApiController,Route("api/auth")]
public sealed class AuthController(TokenService tokens,UserManager<ApplicationUser> users,ApplicationDbContext db,CurrentActor actor,PermissionAccess access):ControllerBase
{
    public sealed record Credentials([Required,EmailAddress,MaxLength(256)]string Email,[Required,MaxLength(128)]string Password);
    public sealed record Registration([Required,EmailAddress,MaxLength(256)]string Email,[Required,MinLength(12),MaxLength(128)]string Password,[Required] string ConfirmPassword);
    public sealed record Refresh([Required,MaxLength(64)]string RefreshToken);
    [AllowAnonymous,HttpPost("login")]
    [ProducesResponseType(typeof(TokenResponse),200)]
    public Task<TokenResponse> Login(Credentials input)=>tokens.LoginAsync(input.Email,input.Password);
    [AllowAnonymous,HttpPost("register")]
    [ProducesResponseType(typeof(AccountCreatedResponse),201)]
    public async Task<IActionResult> Register(Registration input)
    {
        if(input.Password!=input.ConfirmPassword)throw new BusinessException("Mật khẩu xác nhận không khớp.","password_confirmation_mismatch");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user=new ApplicationUser {Email=input.Email.Trim(),UserName=input.Email.Trim()};
        PermissionAccess.Check(await users.CreateAsync(user,input.Password));PermissionAccess.Check(await users.AddToRoleAsync(user,AppRoles.Customer));
        db.PointAccounts.Add(new PointAccount {UserId=user.Id});await db.SaveChangesAsync();await tx.CommitAsync();
        return StatusCode(201,new {user.Id,user.Email});
    }
    [AllowAnonymous,HttpPost("refresh")]
    [ProducesResponseType(typeof(TokenResponse),200)]
    public Task<TokenResponse> Renew(Refresh input)=>tokens.RefreshAsync(input.RefreshToken);
    [Authorize,HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromQuery]bool all=false){await tokens.LogoutAsync(User,all);return NoContent();}
    [Authorize,HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserResponse),200)]
    public async Task<object> Me(){var user=await actor.RequireUserAsync();return new {user.Id,user.Email,roles=await users.GetRolesAsync(user),permissions=await access.ForUserAsync(user.Id)};}
}
