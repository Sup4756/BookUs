using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace BookUs.Frontend.Infrastructure;
public sealed class BindingValidationFilter:IPageFilter
{
    public void OnPageHandlerSelected(PageHandlerSelectedContext context){}
    public void OnPageHandlerExecuted(PageHandlerExecutedContext context){}
    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if(!context.ModelState.IsValid)
        {
            var errors=context.ModelState.Where(x=>x.Value!.Errors.Count>0).ToDictionary(x=>x.Key,x=>x.Value!.Errors.Select(e=>string.IsNullOrEmpty(e.ErrorMessage)?"Giá trị không hợp lệ.":e.ErrorMessage).ToArray());
            throw new ApiFault(400,"validation_failed","Thông tin biểu mẫu chưa đúng định dạng.",new JsonObject{["errors"]=JsonSerializer.SerializeToNode(errors)});
        }
    }
}
