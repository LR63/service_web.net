using GameServerApi.Exceptions;
using GameServerApi.Models.DTO;

namespace GameServerApi.Middlewares;

public class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    private readonly RequestDelegate _next = next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger = logger;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (GameException ex)
        {
            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(new ErrorResponse(ex.Message, ex.Code));
            _logger.LogWarning("Game Exception from {method} in path {path} with code {code} : {message}", [context.Request.Method, context.Request.Path, ex.Code, ex.Message]);
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new ErrorResponse("Internal Server Error", "INTERNAL_SERVER_ERROR"));
            _logger.LogError(ex, "Unhandled exception: {method} {path}", context.Request.Method, context.Request.Path);
        }
    }
}
