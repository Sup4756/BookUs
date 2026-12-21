using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Admin.DiscountCodes;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty] public CodeInput Input { get; set; } = new();
    public List<DiscountCode> Codes { get; private set; } = [];
    [TempData] public string? Notice { get; set; }

    public class CodeInput
    {
        public int? Id { get; set; }
        [Required(ErrorMessage = "Nhập mã giảm giá."), StringLength(32, MinimumLength = 3)] public string Code { get; set; } = "";
        [Range(1, 100, ErrorMessage = "Phần trăm phải từ 1 đến 100.")] public int Percent { get; set; } = 20;
        [Range(0, 9999999999, ErrorMessage = "Giá trị đơn tối thiểu không hợp lệ.")] public decimal MinimumSubtotal { get; set; } = 50000;
        [Range(1, 9999999999, ErrorMessage = "Mức giảm tối đa phải lớn hơn 0.")] public decimal MaximumDiscount { get; set; } = 20000;
        public bool IsActive { get; set; } = true;
    }

    public async Task<IActionResult> OnGetAsync(int? editId)
    {
        await LoadAsync();
        if (editId.HasValue)
        {
            var item = Codes.SingleOrDefault(x => x.Id == editId);
            if (item is null) return NotFound();
            Input = new() { Id = item.Id, Code = item.Code, Percent = item.Percent,
                MinimumSubtotal = item.MinimumSubtotal, MaximumDiscount = item.MaximumDiscount, IsActive = item.IsActive };
        }
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var code = (Input.Code ?? "").Trim().ToUpperInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9_-]{3,32}$"))
            ModelState.AddModelError("Input.Code", "Dùng 3–32 chữ cái A–Z, số, dấu gạch ngang hoặc gạch dưới.");
        if (await db.DiscountCodes.AnyAsync(x => x.Code == code && x.Id != Input.Id))
            ModelState.AddModelError("Input.Code", "Mã này đã tồn tại.");
        if (Input.Id.HasValue)
        {
            var saved = await db.DiscountCodes.FindAsync(Input.Id.Value);
            if (saved is null) return NotFound();
            if (saved.Code != code && await db.Orders.AnyAsync(x => x.DiscountCode == saved.Code))
                ModelState.AddModelError("Input.Code", "Mã đã dùng trong đơn hàng; chỉ sửa mức giảm hoặc ẩn mã.");
        }
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        var item = Input.Id.HasValue ? await db.DiscountCodes.FindAsync(Input.Id.Value) : new DiscountCode();
        if (item is null) return NotFound();
        item.Code = code;
        item.Percent = Input.Percent;
        item.MinimumSubtotal = Input.MinimumSubtotal;
        item.MaximumDiscount = Input.MaximumDiscount;
        item.IsActive = Input.IsActive;
        if (!Input.Id.HasValue) db.DiscountCodes.Add(item);
        await db.SaveChangesAsync();
        Notice = "Đã lưu mã giảm giá " + code + ".";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        var item = await db.DiscountCodes.FindAsync(id);
        if (item is null) return NotFound();
        item.IsActive = !item.IsActive;
        await db.SaveChangesAsync();
        Notice = item.IsActive ? $"Đã hiện mã {item.Code}." : $"Đã ẩn mã {item.Code}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var item = await db.DiscountCodes.FindAsync(id);
        if (item is null) return NotFound();
        if (await db.Orders.AnyAsync(x => x.DiscountCode == item.Code))
        {
            Notice = $"Mã {item.Code} đã được dùng trong đơn hàng; hãy ẩn mã để giữ lịch sử.";
            return RedirectToPage();
        }
        db.DiscountCodes.Remove(item);
        await db.SaveChangesAsync();
        Notice = $"Đã xóa mã {item.Code}.";
        return RedirectToPage();
    }

    private async Task LoadAsync() => Codes = await db.DiscountCodes.AsNoTracking().OrderBy(x => x.Code).ToListAsync();
}
