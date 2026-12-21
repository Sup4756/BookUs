using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public sealed class ApiProblem : ProblemDetails
{
    public required string Code {get;init;}
    public required string TraceId {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string,string[]>? Errors {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public IReadOnlyList<CartIssue>? Items {get;init;}
    public static ApiProblem Create(HttpContext context,int status,string? title=null,string? code=null,Dictionary<string,string[]>? errors=null,IReadOnlyList<CartIssue>? items=null)=>new()
    {
        Type="about:blank",Status=status,Instance=context.Request.Path,TraceId=context.TraceIdentifier,
        Code=code??status switch {400=>"invalid_request",401=>"unauthenticated",403=>"forbidden",404=>"not_found",405=>"method_not_allowed",409=>"data_conflict",413=>"request_too_large",415=>"unsupported_media_type",_=>"server_error"},
        Title=title??status switch {400=>"Dữ liệu không hợp lệ.",401=>"Cần xác thực hợp lệ.",403=>"Không có quyền.",404=>"Không tìm thấy.",405=>"Phương thức không được hỗ trợ.",409=>"Dữ liệu đã thay đổi hoặc bị trùng.",413=>"Yêu cầu vượt giới hạn dung lượng.",415=>"Content-Type không được hỗ trợ.",_=>"Không xử lý được yêu cầu."},
        Errors=errors,Items=items
    };
    public static ApiProblem FromException(HttpContext context,Exception error)=>error switch
    {
        ConflictException conflict=>Create(context,409,conflict.Message,conflict.Code,items:conflict.Items),
        BusinessException business=>Create(context,400,business.Message,business.Code),
        ValidationException validation=>Create(context,400,validation.Message,"validation_failed"),
        UnauthorizedAccessException=>Create(context,context.User.Identity?.IsAuthenticated==true?403:401),
        KeyNotFoundException=>Create(context,404),
        DbUpdateConcurrencyException=>Create(context,409,code:"stale_version"),
        DbUpdateException=>Create(context,409),
        Microsoft.Data.SqlClient.SqlException {Number:1205 or 2601 or 2627}=>Create(context,409),
        InvalidOperationException wrapped when HasSqlConflict(wrapped.InnerException)=>Create(context,409),
        BadHttpRequestException bad=>Create(context,bad.StatusCode),
        ArgumentException=>Create(context,400),
        _=>Create(context,500)
    };
    // EF can wrap a SQL Server deadlock in its transient-failure exception.
    private static bool HasSqlConflict(Exception? error)
    {
        for(;error is not null;error=error.InnerException)
            if(error is Microsoft.Data.SqlClient.SqlException {Number:1205 or 2601 or 2627})return true;
        return false;
    }
    public async Task WriteAsync(HttpContext context)
    {
        context.Response.StatusCode=Status??500;
        if(Status==401)context.Response.Headers.WWWAuthenticate="Bearer";
        await context.Response.WriteAsJsonAsync(this,options:(System.Text.Json.JsonSerializerOptions?)null,contentType:"application/problem+json",cancellationToken:context.RequestAborted);
    }
}
