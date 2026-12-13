using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public class ApiExceptionFilter(ILogger<ApiExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var error = context.Exception;
        int status;
        string message;
        if (error is UnauthorizedAccessException) { status = 403; message = "Bạn không có quyền thực hiện thao tác."; }
        else if (error is InvalidOperationException or ValidationException) { status = 400; message = error.Message; }
        else if (error is DbUpdateException)
        {
            status = 409; message = "Dữ liệu đã thay đổi hoặc yêu cầu trùng; hãy tải lại và thử lại.";
            logger.LogWarning("Database conflict in {Action}", context.ActionDescriptor.DisplayName);
        }
        else return;
        context.Result = new ObjectResult(new ProblemDetails { Status = status, Title = message }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}

