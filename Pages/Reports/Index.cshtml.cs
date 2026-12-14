using BookUs.Models;
using BookUs.Services;

namespace BookUs.Pages.Reports;

public class IndexModel(ModerationService moderation) : UiPage
{
    public List<ModerationReport> Reports { get; set; } = [];
    public async Task OnGetAsync() => Reports = await moderation.MyReportsAsync();
}
