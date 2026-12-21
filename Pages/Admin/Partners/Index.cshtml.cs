using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Services;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Partners;

public class IndexModel(ApplicationDbContext db,CatalogManagementService catalog) : UiPage
{
    public List<Author> Authors { get; private set; } = [];
    public List<Publisher> Publishers { get; private set; } = [];
    [BindProperty] public Entry Input { get; set; } = new();
    [BindProperty] public string Editor { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? Tab { get; set; } = "authors";
    public bool ShowPublishers => Tab == "publishers";
    public class Entry
    {
        public int? Id { get; set; }
        [Required, MaxLength(200)] public string Name { get; set; } = "";
        [MaxLength(2000)] public string? Bio { get; set; }
    }
    public async Task OnGetAsync(int? editId = null)
    {
        Tab = ShowPublishers ? "publishers" : "authors";
        if (ShowPublishers) Publishers = await db.Publishers.OrderBy(x => x.Name).ToListAsync();
        else Authors = await db.Authors.OrderBy(x => x.FullName).ToListAsync();
        if (editId.HasValue)
        {
            if (ShowPublishers && Publishers.FirstOrDefault(x => x.Id == editId) is { } publisher)
                Input = new() { Id = publisher.Id, Name = publisher.Name };
            else if (!ShowPublishers && Authors.FirstOrDefault(x => x.Id == editId) is { } author)
                Input = new() { Id = author.Id, Name = author.FullName, Bio = author.Bio };
        }
    }
    public Task<IActionResult> OnPostAuthorAsync()=>SavePartnerAsync(false);
    public Task<IActionResult> OnPostPublisherAsync()=>SavePartnerAsync(true);
    private Task<IActionResult> SavePartnerAsync(bool publisher)=>RunFormAsync(async()=>
    {
        if(!ModelState.IsValid)throw new InvalidOperationException("Thông tin đối tác không hợp lệ.");
        await catalog.SavePartnerAsync(publisher,Input.Id,Input.Name,Input.Bio);
        TempData["Notice"]="Đã lưu đối tác.";return RedirectToPage(new {tab=publisher?"publishers":"authors"});
    });
    public Task<IActionResult> OnPostDeleteAuthorAsync(int id)=>RunAsync(async()=>
    {await catalog.DeletePartnerAsync(false,id);return RedirectToPage(new {tab="authors"});});
    public Task<IActionResult> OnPostDeletePublisherAsync(int id)=>RunAsync(async()=>
    {await catalog.DeletePartnerAsync(true,id);return RedirectToPage(new {tab="publishers"});});

    private async Task<IActionResult> RunFormAsync(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException)
        {
            Tab = Editor == "publisher" ? "publishers" : "authors";
            ModelState.AddModelError("Input.Name", ex is DbUpdateException ? "Không lưu được; kiểm tra dữ liệu liên quan." : ex.Message);
            await OnGetAsync();
            return Page();
        }
    }
}
