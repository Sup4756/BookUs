using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace BookUs.Services;
public class ApiExceptionFilter(ILogger<ApiExceptionFilter> logger):IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var problem=ApiProblem.FromException(context.HttpContext,context.Exception);
        if(problem.Status==500)logger.LogError("Controller failure {Type}; trace {Trace}",context.Exception.GetType().Name,context.HttpContext.TraceIdentifier);
        context.Result=new ObjectResult(problem){StatusCode=problem.Status,ContentTypes={"application/problem+json"}};
        context.ExceptionHandled=true;
    }
}
