using Serilog.Context;

namespace FileSearch.Api.Middleware;

public class RequestLoggingMiddleware(ILogger<RequestLoggingMiddleware> logger) : IMiddleware
{

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        using (LogContext.PushProperty("TraceId", context.TraceIdentifier))
        {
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
                if (!exceptionOccured)
                {
                    var statusCode = context.Response.StatusCode;
                    var level = MapLogLevel(statusCode);

                    logger.Log(level,
                        "HTTP {Method} {Path} completed wwith {StatusCode}",
                        context.Request.Method,
                        context.Request.Path,
                        statusCode);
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