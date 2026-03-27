using System.Diagnostics;
using System.Net;
using FileSearch.Api.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Elastic.Transport;

namespace FileSearch.Api.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const HttpStatusCode ServerError = HttpStatusCode.InternalServerError;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var stopwatch = context.Items["RequestStopwatch"] as Stopwatch;
        var elapsed = stopwatch?.ElapsedMilliseconds ?? 0;

        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        logger.LogError(
            exception,
            "Unhandled exception occured. TraceId: {TraceId}, Duration {Duration}ms",
            traceId,
            elapsed);

        var (statusCode, title) = MapException(exception);

        var problem = new ProblemDetailsWithTrace
        {
            Title = title,
            Detail = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development"
                ? exception.Message
                : "An unexpected error occured. Please contact support if the problem persists.",
            Status = (int)statusCode,
            Instance = context.Request.Path,
            TraceId = traceId
        };

        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }

    private static (HttpStatusCode statusCode, string title) MapException(Exception ex)
    {
        return ex switch
        {
            TransportException   => (ServerError, "Elastic Search error"),
            _ => (ServerError, "An error occured while processing your request")
        };
    }
}