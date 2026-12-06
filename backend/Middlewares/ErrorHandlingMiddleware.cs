using System.Net;
using System.Text.Json;

namespace RadiologyHis.Api.Middlewares;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ErrorHandlingMiddleware(
        RequestDelegate next,
        ILogger<ErrorHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred.");
            await HandleExceptionAsync(context, ex);
        }
    }

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        // The exception message can carry SQL fragments, file paths or connection
        // details, so it is only echoed back on a developer machine.
        object response = _environment.IsDevelopment()
            ? new
            {
                statusCode = context.Response.StatusCode,
                message = "An unexpected error occurred.",
                detail = exception.Message
            }
            : new
            {
                statusCode = context.Response.StatusCode,
                message = "An unexpected error occurred."
            };

        return context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
