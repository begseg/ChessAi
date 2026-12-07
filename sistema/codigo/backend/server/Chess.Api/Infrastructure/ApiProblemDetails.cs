using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Chess.Api.Infrastructure;

/// <summary>Creates the stable, safe RFC 7807 contract returned by every HTTP failure surface.</summary>
internal static class ApiProblemDetails
{
    public const string ContentType = "application/problem+json";

    public static ProblemDetails Create(HttpContext context, int status, string title, string code, string? detail = null) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
        Extensions =
        {
            ["code"] = code,
            ["correlationId"] = context.TraceIdentifier
        }
    };

    public static ValidationProblemDetails Validation(HttpContext context, ModelStateDictionary modelState) => new(modelState)
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "The request is invalid.",
        Extensions =
        {
            ["code"] = "request.validation_failed",
            ["correlationId"] = context.TraceIdentifier
        }
    };
}
