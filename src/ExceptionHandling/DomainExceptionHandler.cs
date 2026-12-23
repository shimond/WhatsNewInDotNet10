using Microsoft.AspNetCore.Diagnostics;

namespace ExceptionHandlingDemo;

// Maps domain exceptions to ProblemDetails in one place.
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails,
    ILogger<DomainExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            ProductNotFoundException => (StatusCodes.Status404NotFound, "Product not found"),
            OutOfStockException => (StatusCodes.Status409Conflict, "Not enough stock"),
            _ => (0, "")
        };
        if (status == 0) return false;   // not ours: the next handler, or the default 500

        // .NET 10: the exception handler middleware no longer logs exceptions that an
        // IExceptionHandler handled, so log here (once, at the level you want).
        log.LogWarning(ex, "{Title}", title);

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new()
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = { Title = title, Detail = ex.Message, Status = status }
        });
    }
}
