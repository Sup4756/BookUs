using System.ComponentModel.DataAnnotations;
namespace BookUs.Models;

public enum ReadingStatus { WantToRead, Reading, Read }
public enum ModerationStatus { Pending, Approved, Rejected, Hidden }
public static class ReadingLabels
{
    public static string Label(this ReadingStatus s) => s switch { ReadingStatus.WantToRead => "Muốn đọc", ReadingStatus.Reading => "Đang đọc", _ => "Đã đọc" };
    public static string Label(this ModerationStatus s) => s switch { ModerationStatus.Pending => "Chờ duyệt", ModerationStatus.Approved => "Đã duyệt", ModerationStatus.Rejected => "Bị từ chối", _ => "Đã ẩn" };
}
public class BookshelfEntry
{
    public int Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public ReadingStatus Status { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
// Shared CLR fields only; Review and Quote are separate EF roots.
public abstract class ReaderContent
{
    public int Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    [MaxLength(5000)] public string Body { get; set; } = "";
    public ModerationStatus Status { get; set; }
    public bool IsDeleted { get; set; }
    [MaxLength(1000)] public string? RejectionReason { get; set; }
    [MaxLength(450)] public string? ModeratorId { get; set; }
    public DateTime? ModeratedAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    [ConcurrencyCheck] public Guid Revision { get; set; } = Guid.NewGuid();
}
public class BookReview : ReaderContent { public int Rating { get; set; } }
public class BookQuote : ReaderContent
{
    public int? PageNumber { get; set; }
    public Guid SubmissionKey { get; set; } = Guid.NewGuid();
}
