using Serilog.Context;

namespace FileSearch.Api.Middleware;

public class RequestLoggingMiddleware(ILogger<RequestLoggingMiddleware> logger) : IMiddleware
{

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        using (LogContext.PushProperty("TraceId", context.TraceIdentifier))
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            context.Items["RequestStopwatch"] = stopwatch;
            var exceptionOccured = false;

            try
            {
                await next(context);
            }
            catch (Exception)
            {
                exceptionOccured = true;
                throw;
            }
            finally
            {
                stopwatch.Stop();
                if (!exceptionOccured)
                {
                    var statusCode = context.Response.StatusCode;
                    var level = MapLogLevel(statusCode);

                    if (level >= LogLevel.Warning)
                    {
                        logger.Log(level,
                            "HTTP {Method} {Path} completed with {StatusCode} | Headers: {Headers}. Request timed at {ElapsedMs}ms",
                            context.Request.Method,
                            context.Request.Path,
                            statusCode,
                            context.Request.Headers,
                            stopwatch.ElapsedMilliseconds);
                    }
                    else
                    {
                        logger.Log(level,
                            "HTTP {Method} {Path} completed with {StatusCode} in {ElapsedMS}ms",
                            context.Request.Method,
                            context.Request.Path,
                            statusCode,
                            stopwatch.ElapsedMilliseconds);
                    }
                    
                }
            }
        }
    }

    private static LogLevel MapLogLevel(int statusCode)
    {
        return statusCode switch
        {
            >= 500 => LogLevel.Error,
            >= 400 => LogLevel.Warning,
            _ => LogLevel.Information
        };
    }
}