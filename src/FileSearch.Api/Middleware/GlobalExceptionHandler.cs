using System.Diagnostics;
using System.Net;
using FileSearch.Api.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace FileSearch.Api.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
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

            
        throw new NotImplementedException();

    }

    private static (HttpStatusCode statusCode, string title) MapException(Exception ex)
    {
        return ex switch
        {
            ElasticSearchException => (HttpStatusCode.InternalServerError, "Elastic Search error"),
            _ => (HttpStatusCode.InternalServerError, "An error occured while processing your request")
        };
    }
}