using BookUs.Backend.Contracts;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookUs.Backend.Controllers;
[ApiController,Authorize,Route("api/profile")]
public sealed class ProfileController(ProfileService profiles):ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ProfileResponse),200)]
    public async Task<object> Get(){var (user,profile,addresses)=await profiles.GetAsync();return new {user.Id,user.Email,phone=user.PhoneNumber,displayName=profile?.DisplayName,addresses=addresses.Select(x=>new {x.Id,x.ReceiverName,x.ReceiverPhone,x.Address,x.IsDefault})};}
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Save(ProfileService.ProfileInput input){await profiles.SaveProfileAsync(input);return NoContent();}
    [HttpPost("addresses")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddAddress(ProfileService.AddressInput input){await profiles.SaveAddressAsync(null,input);return NoContent();}
    [HttpPut("addresses/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EditAddress(long id,ProfileService.AddressInput input){await profiles.SaveAddressAsync(id,input);return NoContent();}
    [HttpDelete("addresses/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAddress(long id){await profiles.DeleteAddressAsync(id);return NoContent();}
}
