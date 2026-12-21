using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public sealed class ProfileService(ApplicationDbContext db, CurrentActor actor, UserManager<ApplicationUser> users)
{
    public sealed class ProfileInput
    {
        [Required(ErrorMessage = "Nhập tên hiển thị."), MaxLength(100)] public string DisplayName { get; set; } = "";
        [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email chưa đúng định dạng."), MaxLength(256)] public string Email { get; set; } = "";
        [RegularExpression(@"^[0-9]{9,11}$", ErrorMessage = "Số điện thoại phải gồm 9–11 chữ số.")] public string? Phone { get; set; }
    }

    public sealed class AddressInput
    {
        [Required(ErrorMessage = "Nhập tên người nhận."), MaxLength(100)] public string ReceiverName { get; set; } = "";
        [Required(ErrorMessage = "Nhập số điện thoại người nhận."), RegularExpression(@"^[0-9]{9,11}$", ErrorMessage = "Số điện thoại phải gồm 9–11 chữ số.")] public string ReceiverPhone { get; set; } = "";
        [Required(ErrorMessage = "Nhập địa chỉ giao hàng."), MaxLength(1000)] public string Address { get; set; } = "";
        public bool IsDefault { get; set; }
    }

    public async Task<(ApplicationUser User, UserProfile? Profile, List<ShippingAddress> Addresses)> GetAsync()
    {
        var user = await actor.RequireUserAsync();
        return (user, await db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id),
            await db.ShippingAddresses.AsNoTracking().Where(x => x.UserId == user.Id).OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).ToListAsync());
    }

    public async Task SaveProfileAsync(ProfileInput input)
    {
        Validator.ValidateObject(input, new ValidationContext(input), true);
        input.DisplayName = input.DisplayName.Trim();
        input.Email = input.Email.Trim();
        input.Phone = input.Phone?.Trim();
        if (input.DisplayName.Length == 0) throw new ValidationException("Tên hiển thị không được để trống.");
        var user = await actor.RequireUserAsync();
        var other = await users.FindByEmailAsync(input.Email);
        if (other is not null && other.Id != user.Id) throw new ValidationException("Email đã được sử dụng.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var profile = await db.UserProfiles.SingleOrDefaultAsync(x => x.UserId == user.Id);
        if (profile is null) db.UserProfiles.Add(new UserProfile { UserId = user.Id, DisplayName = input.DisplayName });
        else profile.DisplayName = input.DisplayName;
        user.Email = input.Email;
        user.UserName = input.Email;
        user.PhoneNumber = input.Phone;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) throw new ValidationException("Không cập nhật được email hoặc số điện thoại.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task SaveAddressAsync(long? id, AddressInput input)
    {
        Validator.ValidateObject(input, new ValidationContext(input), true);
        input.ReceiverName = input.ReceiverName.Trim();
        input.ReceiverPhone = input.ReceiverPhone.Trim();
        input.Address = input.Address.Trim();
        if (input.ReceiverName.Length == 0 || input.ReceiverPhone.Length == 0 || input.Address.Length == 0)
            throw new ValidationException("Điền đầy đủ thông tin địa chỉ.");
        var user = await actor.RequireUserAsync();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var addresses = await db.ShippingAddresses.Where(x => x.UserId == user.Id).ToListAsync();
        var address = id is null ? new ShippingAddress { UserId = user.Id } : addresses.SingleOrDefault(x => x.Id == id.Value)
            ?? throw new UnauthorizedAccessException();
        if (id is null) db.ShippingAddresses.Add(address);
        address.ReceiverName = input.ReceiverName;
        address.ReceiverPhone = input.ReceiverPhone;
        address.Address = input.Address;
        if (input.IsDefault || addresses.Count == 0)
        {
            await db.ShippingAddresses.Where(x => x.UserId == user.Id && x.IsDefault)
                .ExecuteUpdateAsync(x => x.SetProperty(a => a.IsDefault, false));
            foreach (var item in addresses) item.IsDefault = false;
            address.IsDefault = true;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task DeleteAddressAsync(long id)
    {
        var user = await actor.RequireUserAsync();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var address = await db.ShippingAddresses.SingleOrDefaultAsync(x => x.Id == id && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        db.ShippingAddresses.Remove(address);
        if (address.IsDefault)
        {
            var next = await db.ShippingAddresses.Where(x => x.UserId == user.Id && x.Id != id).OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (next is not null) next.IsDefault = true;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
