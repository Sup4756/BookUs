using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Reports;

public class IndexModel(ModerationService moderation, ApplicationDbContext db) : UiPage
{
    public List<ModerationReport> Reports { get; set; } = [];
    public Dictionary<long, string> ResultReasons { get; set; } = [];
    public async Task OnGetAsync()
    {
        Reports = await moderation.MyReportsAsync();
        var ids = Reports.Select(x => x.Id).ToArray();
        ResultReasons = await db.ModerationActions.AsNoTracking().Where(x => ids.Contains(x.ReportId))
            .GroupBy(x => x.ReportId).Select(x => x.OrderByDescending(a => a.Id).First())
            .ToDictionaryAsync(x => x.ReportId, x => x.Reason);
    }
}
