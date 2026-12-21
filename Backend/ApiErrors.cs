using BookUs.Services;
namespace BookUs.Backend;
public sealed class ApiErrors(RequestDelegate next,ILogger<ApiErrors> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try {await next(context);}
        catch(Exception error) when(!context.Response.HasStarted)
        {
            var problem=ApiProblem.FromException(context,error);
            if(problem.Status==500)logger.LogError("Unhandled API failure {Type}; trace {Trace}",error.GetType().Name,context.TraceIdentifier);
            await problem.WriteAsync(context);
        }
    }
}
