using ChubbApacClaims.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ChubbApacClaims.Middleware;

public sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, typeUri) = exception switch
        {
            DomainException => (
                StatusCodes.Status400BadRequest,
                "Invalid Claim Operation",
                "https://chubb.example/problems/invalid-claim-operation"),
            ConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Claim Version Conflict",
                "https://chubb.example/problems/claim-version-conflict"),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
            return false;

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception.Message,
                Type = typeUri
            }
        });
    }
}