using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class UserFollow
{
    public string FollowerUserId { get; set; } = "";
    public string FollowedUserId { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ReadingList
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    public bool IsPublic { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<ReadingListItem> Items { get; set; } = [];
}

public class ReadingListItem
{
    public long Id { get; set; }
    public long ReadingListId { get; set; }
    public int BookId { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public ReadingList ReadingList { get; set; } = null!;
    public Book Book { get; set; } = null!;
}
