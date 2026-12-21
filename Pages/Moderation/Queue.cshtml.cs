using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using BookUs.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Moderation;

public class QueueModel(ModerationService moderation, ApplicationDbContext db,PermissionAccess access,CurrentActor actor) : UiPage
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Kind { get; set; }
    public List<ModerationReport> Reports { get; set; } = [];
    public Dictionary<long, string> ReviewContents { get; set; } = [];
    public Dictionary<long, string> CommentContents { get; set; } = [];
    public Dictionary<long, string> LastReasons { get; set; } = [];
    public bool CanHandlePending {get;private set;}
    public bool CanHandleEscalated {get;private set;}
    public async Task OnGetAsync()
    {
        var user=await actor.RequireUserAsync();var grants=await access.ForUserAsync(user.Id);
        CanHandlePending=grants.Contains(Permissions.Reports);CanHandleEscalated=grants.Contains(Permissions.Escalated);
        Reports = await moderation.QueueAsync(Status, Kind);
        var reviewIds = Reports.Where(x => x.ReviewId != null).Select(x => x.ReviewId!.Value).ToArray();
        var commentIds = Reports.Where(x => x.CommentId != null).Select(x => x.CommentId!.Value).ToArray();
        ReviewContents = await db.BookReviews.AsNoTracking().Where(x => reviewIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Content);
        CommentContents = await db.Comments.AsNoTracking().Where(x => commentIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Content);
        var ids = Reports.Select(x => x.Id).ToArray();
        LastReasons = await db.ModerationActions.AsNoTracking().Where(x => ids.Contains(x.ReportId))
            .GroupBy(x => x.ReportId).Select(x => x.OrderByDescending(a => a.Id).First())
            .ToDictionaryAsync(x => x.ReportId, x => x.Reason);
    }
    public Task<IActionResult> OnPostDecideAsync(long reportId, int version, string decision, string reason) => RunAsync(async () =>
    {
        await moderation.DecideAsync(reportId, version, decision, reason);
        TempData["Notice"] = "Đã lưu kết quả kiểm duyệt.";
        return RedirectToPage(new { Status, Kind });
    }, new { Status, Kind });
}
