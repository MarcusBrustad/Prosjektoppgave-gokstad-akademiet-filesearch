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
                
            }
        }
        throw new NotImplementedException();
    }
}