using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace RequestHub.Api.Errors;

/// <summary>
/// Last line of defence for UNHANDLED exceptions. Registered with
/// <c>AddExceptionHandler&lt;GlobalExceptionHandler&gt;()</c> and run by
/// <c>app.UseExceptionHandler()</c>.
///
/// Contract (see task #6):
///   - The FULL exception (message + stack) is logged server-side via Serilog ONLY.
///   - The client gets a generic RFC 7807 ProblemDetails 500 with a traceId and NOTHING
///     else — no exception message, no stack, no table/connection-string details. This is
///     deliberately environment-independent: it does not leak even in Development.
///
/// We intentionally do NOT use FastEndpoints' <c>UseDefaultExceptionHandler()</c>, which
/// reflects the exception Message back to the caller.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Full detail stays on the server. This is the ONLY place the exception is exposed.
        logger.LogError(
            exception,
            "Unhandled exception processing {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // Correlate the opaque client response with the detailed server log.
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        // Note: only generic, safe fields — no Detail carrying exception.Message.
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
        };
        problem.Extensions["traceId"] = traceId;

        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
        });

        // Always report the exception as handled so nothing downstream (e.g. a default
        // developer error page) can run and leak internals.
        return true;
    }
}
