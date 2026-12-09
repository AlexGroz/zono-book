using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Zono.Application.Common;

namespace Zono.Api.Errors;

/// <summary>"Не найдено" - это не ошибка домена, а состояние HTTP-ресурса: 404.</summary>
public sealed class OrderNotFoundExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;

    public OrderNotFoundExceptionHandler(IProblemDetailsService problemDetails)
    {
        _problemDetails = problemDetails;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not OrderNotFoundException notFound)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Order not found",
                Detail = notFound.Message,
                Type = "https://httpstatuses.io/404",
            },
        });
    }
}
