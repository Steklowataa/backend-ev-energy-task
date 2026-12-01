using backend.Models.Dto;
using Microsoft.AspNetCore.Diagnostics;

namespace backend.Services;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (ct.IsCancellationRequested)
            return true; 

        var (status, response) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Request failed with status {Status}", status);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(response, ct);
        return true;
    }

    private static (int Status, ErrorResponse Response) Map(Exception exception) => exception switch
    {
        ApiException api => (api.StatusCode, new ErrorResponse(api.Code, api.Message)),
        HttpRequestException or TaskCanceledException => (
            StatusCodes.Status502BadGateway,
            new ErrorResponse(ErrorCodes.UpstreamUnavailable, "An upstream service is unavailable.")),
        _ => (
            StatusCodes.Status500InternalServerError,
            new ErrorResponse(ErrorCodes.Unexpected, "Unexpected server error."))
    };
}