using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Moderation;
public class QueueModel(ApiClient api):ApiPage(api)
{
    [BindProperty(SupportsGet=true)]public string? Status{get;set;}[BindProperty(SupportsGet=true)]public string? Kind{get;set;}
    public List<ModerationReport> Reports{get;set;}=[];public Dictionary<long,string> ReviewContents{get;set;}=[];public Dictionary<long,string> CommentContents{get;set;}=[];public Dictionary<long,string> LastReasons{get;set;}=[];
    public bool CanHandlePending=>Api.Has("Report.Handle");public bool CanHandleEscalated=>Api.Has("Report.HandleEscalated");
    public async Task OnGetAsync(){Reports=await Api.Get<List<ModerationReport>>("api/moderation/reports?"+ApiClient.Query(("status",Status),("kind",Kind)));foreach(var r in Reports){var detail=await Api.Get<JsonObject>($"api/moderation/reports/{r.Id}");if(r.ReviewId is long review)ReviewContents[review]=detail["review"]!["content"]!.GetValue<string>();if(r.CommentId is long comment)CommentContents[comment]=detail["comment"]!["content"]!.GetValue<string>();var action=detail["actions"]!.AsArray().LastOrDefault();if(action is not null)LastReasons[r.Id]=action["reason"]!.GetValue<string>();}}
    public Task<IActionResult> OnPostDecideAsync(long reportId,int version,string decision,string reason)=>RunAsync(async()=>{await Api.Post($"api/moderation/reports/{reportId}/decision",new{version,action=decision,reason});},new{Status,Kind});
}
