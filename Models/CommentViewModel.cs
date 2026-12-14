namespace BookUs.Models;

public sealed record CommentViewModel(BookComment Comment, int BookId, int LikeCount, bool Liked,
    string? ViewerId, string AuthorName, string? ReplyToName);
