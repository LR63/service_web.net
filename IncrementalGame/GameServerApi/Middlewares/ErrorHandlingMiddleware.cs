using GameServerApi.Exceptions;
using GameServerApi.Models.DTO;

namespace GameServerApi.Middlewares;

public class ErrorHandlingMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (GameException ex)
        {
            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(new ErrorResponse (ex.Message, ex.Code));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new ErrorResponse ("Internal Server Error", "INTERNAL_SERVER_ERROR"));
            Console.WriteLine($"Unhandled exception: {context.Request.Method} {context.Request.Path}");
        }
    }
}
