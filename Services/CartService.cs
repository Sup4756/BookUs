using System.Data;
using System.Security.Cryptography;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public class CartService(ApplicationDbContext db, IHttpContextAccessor http, CurrentActor actor)
{
    private const string CookieName = "BookUs.GuestCart";
    private string GuestHash()
    {
        var context = http.HttpContext ?? throw new InvalidOperationException("Thiếu phiên HTTP.");
        if (context.Items.TryGetValue(CookieName, out var saved)) return (string)saved!;
        var token = context.Request.Cookies[CookieName];
        if (token is null || token.Length != 64 || !token.All(char.IsAsciiHexDigit))
        {
            token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            context.Response.Cookies.Append(CookieName, token, new CookieOptions
            {
                HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax,
                IsEssential = true, MaxAge = TimeSpan.FromDays(30), Path = "/"
            });
        }
        var hash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
        context.Items[CookieName] = hash;
        return hash;
    }

    public async Task<Cart> GetAsync()
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var cart = await ResolveAsync();
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return cart;
    }

    private async Task<Cart> ResolveAsync()
    {
        var guestHash = GuestHash();
        var guest = await db.Carts.IgnoreQueryFilters().Include(x => x.Items).ThenInclude(x => x.Book)
            .SingleOrDefaultAsync(x => x.GuestTokenHash == guestHash && x.State == "Active");
        if (http.HttpContext?.User.Identity?.IsAuthenticated != true)
        {
            if (guest is not null) return guest;
            guest = new Cart { GuestTokenHash = guestHash };
            db.Carts.Add(guest);
            return guest;
        }
        var user = await actor.RequireUserAsync();
        var cart = await db.Carts.IgnoreQueryFilters().Include(x => x.Items).ThenInclude(x => x.Book)
            .SingleOrDefaultAsync(x => x.UserId == user.Id && x.State == "Active");
        if (cart is null)
        {
            if (guest is not null)
            {
                guest.GuestTokenHash = null;
                guest.UserId = user.Id;
                return guest;
            }
            cart = new Cart { UserId = user.Id };
            db.Carts.Add(cart);
        }
        if (guest is not null)
        {
            foreach (var item in guest.Items)
            {
                var existing = cart.Items.SingleOrDefault(x => x.BookId == item.BookId);
                if (existing is null)
                    cart.Items.Add(new CartItem { BookId = item.BookId, Quantity = item.Quantity, Book = item.Book });
                else existing.Quantity = checked(existing.Quantity + item.Quantity);
            }
            // Keep every quantity; the cart page explains lines needing adjustment.
            guest.State = "Merged";
            cart.UpdatedAt = DateTime.UtcNow;
        }
        return cart;
    }

    public async Task SetAsync(int bookId, int quantity, bool add)
    {
        if (quantity < 0 || (add && quantity == 0)) throw new InvalidOperationException("Số lượng phải là số nguyên dương.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var cart = await ResolveAsync();
        var existing = cart.Items.SingleOrDefault(x => x.BookId == bookId);
        if (!add && quantity == 0)
        {
            if (existing is not null) db.CartItems.Remove(existing);
        }
        else
        {
            var book = await db.Books.SingleOrDefaultAsync(x => x.Id == bookId)
                ?? throw new InvalidOperationException("Sách không còn được phép bán.");
            var finalQuantity = add ? checked((existing?.Quantity ?? 0) + quantity) : quantity;
            if (finalQuantity > book.StockQuantity) throw new InvalidOperationException("Số lượng vượt tồn kho hiện tại.");
            if (existing is null) cart.Items.Add(new CartItem { BookId = bookId, Book = book, Quantity = finalQuantity });
            else { existing.Quantity = finalQuantity; existing.UpdatedAt = DateTime.UtcNow; }
        }
        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}

