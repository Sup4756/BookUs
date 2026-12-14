using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public class ReadingService(ApplicationDbContext db, CurrentActor actor)
{
    public async Task SetFollowAsync(string targetId, bool follow)
    {
        var user = await actor.RequireUserAsync();
        if (user.Id == targetId) throw new InvalidOperationException("Không thể theo dõi chính mình.");
        if (!await db.Users.AnyAsync(x => x.Id == targetId && !x.IsLocked)) throw new InvalidOperationException("Không tìm thấy độc giả.");
        var existing = await db.UserFollows.FindAsync(user.Id, targetId);
        if (follow && existing is null) db.UserFollows.Add(new UserFollow { FollowerUserId = user.Id, FollowedUserId = targetId });
        if (!follow && existing is not null) db.UserFollows.Remove(existing);
        await db.SaveChangesAsync();
    }

    public async Task<ReadingList> GetListAsync(long id)
    {
        var viewerId = (await actorIdAsync());
        var list = await db.ReadingLists.Include(x => x.Items).ThenInclude(x => x.Book)
            .SingleOrDefaultAsync(x => x.Id == id && (x.IsPublic || x.UserId == viewerId));
        return list ?? throw new UnauthorizedAccessException();
    }

    public async Task<ReadingList> SaveListAsync(long? id, string name, bool isPublic)
    {
        var user = await actor.RequireUserAsync();
        name = name?.Trim() ?? "";
        if (name.Length is < 1 or > 100) throw new InvalidOperationException("Tên danh sách cần từ 1 đến 100 ký tự.");
        var list = id.HasValue
            ? await db.ReadingLists.SingleOrDefaultAsync(x => x.Id == id && x.UserId == user.Id) ?? throw new UnauthorizedAccessException()
            : new ReadingList { UserId = user.Id };
        list.Name = name;
        list.IsPublic = isPublic;
        if (!id.HasValue) db.ReadingLists.Add(list);
        await db.SaveChangesAsync();
        return list;
    }

    public async Task DeleteListAsync(long id)
    {
        var user = await actor.RequireUserAsync();
        var list = await db.ReadingLists.IgnoreQueryFilters().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        db.ReadingListItems.RemoveRange(list.Items);
        db.ReadingLists.Remove(list);
        await db.SaveChangesAsync();
    }

    public async Task SetBookAsync(long listId, int bookId, bool add)
    {
        var user = await actor.RequireUserAsync();
        if (!await db.ReadingLists.AnyAsync(x => x.Id == listId && x.UserId == user.Id)) throw new UnauthorizedAccessException();
        var item = await db.ReadingListItems.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.ReadingListId == listId && x.BookId == bookId);
        if (add && item is null)
        {
            if (!await db.Books.AnyAsync(x => x.Id == bookId)) throw new InvalidOperationException("Sách không còn hiển thị.");
            db.ReadingListItems.Add(new ReadingListItem { ReadingListId = listId, BookId = bookId });
        }
        if (!add && item is not null) db.ReadingListItems.Remove(item);
        await db.SaveChangesAsync();
    }

    private async Task<string?> actorIdAsync()
    {
        try { return (await actor.RequireUserAsync()).Id; }
        catch (UnauthorizedAccessException) { return null; }
    }
}
