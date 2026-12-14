using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class BookComment
{
    public long Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    public long ReviewId { get; set; }
    public long? ParentCommentId { get; set; }
    public string? ReplyToUserId { get; set; }
    [Required, MaxLength(2000)] public string Content { get; set; } = "";
    public bool IsHidden { get; set; }
    public bool IsDeleted { get; set; }
    public string? DeletedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class BookLike
{
    public string UserId { get; set; } = "";
    public int BookId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ReviewLike
{
    public string UserId { get; set; } = "";
    public long ReviewId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CommentLike
{
    public string UserId { get; set; } = "";
    public long CommentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ModerationReport
{
    public long Id { get; set; }
    [Required] public string ReporterUserId { get; set; } = "";
    public long? ReviewId { get; set; }
    public long? CommentId { get; set; }
    [Required, MaxLength(30)] public string ReasonCode { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
    [Required, MaxLength(20)] public string Status { get; set; } = "Pending";
    public string? AssignedToUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public int Version { get; set; }
}

public class ModerationAction
{
    public long Id { get; set; }
    public long ReportId { get; set; }
    [Required] public string ActorUserId { get; set; } = "";
    [Required, MaxLength(30)] public string Action { get; set; } = "";
    [MaxLength(20)] public string? FromStatus { get; set; }
    [Required, MaxLength(20)] public string ToStatus { get; set; } = "";
    [Required, MaxLength(1000)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
