using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages;

public abstract class UiPage : PageModel
{
    protected async Task<IActionResult> RunAsync(Func<Task<IActionResult>> action, object? errorRouteValues = null)
    {
        try { return await action(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (Exception ex) when (ex is InvalidOperationException or ValidationException)
        { TempData["Error"] = ex.Message; return RedirectToPage(null, errorRouteValues); }
        catch (DbUpdateException)
        { TempData["Error"] = "Dữ liệu đã thay đổi; hãy tải lại và thử lại."; return RedirectToPage(null, errorRouteValues); }
    }
}

