using BookUs.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.Moderation;

public class QueueModel : UiPage
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Kind { get; set; }
    public List<ModerationReport> Reports { get; set; } = [];
    public Dictionary<long, string> ReviewContents { get; set; } = [];
    public Dictionary<long, string> CommentContents { get; set; } = [];
    public Dictionary<long, string> LastReasons { get; set; } = [];
    // Trang kiểm duyệt được tạm ẩn cho đến khi hoàn thiện luồng xử lý.
    public IActionResult OnGet() => NotFound();
    public IActionResult OnPostDecide() => NotFound();
}
