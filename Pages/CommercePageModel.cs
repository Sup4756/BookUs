using BookUs.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookUs.Pages;

/// <summary>Lớp cơ sở cho các trang giỏ hàng / đặt hàng: gửi thông báo (flash) hiển thị ở _Layout.</summary>
public abstract class CommercePageModel : PageModel
{
    protected void Flash(ServiceResult result) =>
        TempData[result.Success ? "CartMsg" : "CartError"] = result.Message;

    protected void FlashOk(string message) => TempData["CartMsg"] = message;

    protected void FlashError(string message) => TempData["CartError"] = message;
}
