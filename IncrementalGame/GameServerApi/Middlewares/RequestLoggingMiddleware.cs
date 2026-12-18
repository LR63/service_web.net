namespace GameServerApi.Middlewares;

public class RequestLoggingMiddleware(RequestDelegate _next, ILogger<RequestLoggingMiddleware> _logger)
{
    private readonly RequestDelegate _next = _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger = _logger;

    public async Task InvokeAsync(HttpContext context)
    {
        _logger.LogDebug("Request: {method} {path}", [context.Request.Method, context.Request.Path]);

        await _next(context);

        _logger.LogDebug("Response: {statusCode}", context.Response.StatusCode);
    }
}