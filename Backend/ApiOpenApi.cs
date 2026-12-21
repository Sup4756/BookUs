using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
namespace BookUs.Backend;

public static class ApiOpenApi
{
    public static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer((document,context,cancellation)=>
        {
            document.Components??=new();document.Components.SecuritySchemes??=new Dictionary<string,IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"]=new OpenApiSecurityScheme{Type=SecuritySchemeType.Http,Scheme="bearer",BearerFormat="JWT"};
            return Task.CompletedTask;
        });
        options.AddOperationTransformer(async(operation,context,cancellation)=>
        {
            var metadata=context.Description.ActionDescriptor.EndpointMetadata;
            var secured=metadata.OfType<IAuthorizeData>().Any()&&!metadata.OfType<IAllowAnonymous>().Any();
            if(secured)operation.Security=[new OpenApiSecurityRequirement{[new OpenApiSecuritySchemeReference("Bearer",context.Document)]=[]}];
            if(context.Description.RelativePath?.StartsWith("api/payments/vnpay/ipn",StringComparison.Ordinal)==true)return;
            var schema=await context.GetOrCreateSchemaAsync(typeof(ApiProblem),cancellationToken:cancellation);
            operation.Responses??=new OpenApiResponses();
            var statuses=secured?new[]{400,401,403,404,405,409,413,415,500}:new[]{400,401,404,405,409,413,415,500};
            foreach(var status in statuses)
                operation.Responses[status.ToString()]=new OpenApiResponse
                {
                    Description=status switch {400=>"Validation or invalid pagination",401=>"Missing, invalid or revoked session",403=>"Permission or ownership denied",404=>"Resource not found",405=>"HTTP method not allowed",409=>"Stale version, state or checkout conflict",413=>"Request too large",415=>"Unsupported media type",_=>"Sanitized server error"},
                    Content=new Dictionary<string,OpenApiMediaType>{["application/problem+json"]=new(){Schema=schema}}
                };
        });
    }
}
