using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaseManager.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId =
            httpContext.Items["CorrelationId"]?.ToString()
            ?? httpContext.TraceIdentifier;

        _logger.LogError(
            exception,
            "Unhandled exception for {Method} {Path}. " +
            "CorrelationId: {CorrelationId}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            correlationId
        );

        var statusCode = exception switch
        {
            DbUpdateConcurrencyException =>
                StatusCodes.Status409Conflict,

            BadHttpRequestException badRequest =>
                badRequest.StatusCode,

            _ =>
                StatusCodes.Status500InternalServerError
        };

        var title = statusCode switch
        {
            StatusCodes.Status400BadRequest =>
                "Niepoprawne żądanie",

            StatusCodes.Status409Conflict =>
                "Konflikt aktualizacji",

            StatusCodes.Status500InternalServerError =>
                "Wewnętrzny błąd serwera",

            _ =>
                "Błąd przetwarzania żądania"
        };

        var detail = statusCode switch
        {
            StatusCodes.Status400BadRequest =>
                "Przesłane żądanie jest niepoprawne.",

            StatusCodes.Status409Conflict =>
                "Dane zostały zmodyfikowane przez innego użytkownika.",

            StatusCodes.Status500InternalServerError =>
                "Wystąpił nieoczekiwany błąd. " +
                "Skontaktuj się z administratorem systemu.",

            _ =>
                "Nie udało się przetworzyć żądania."
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Type = "about:blank"
        };

        problemDetails.Extensions["correlationId"] =
            correlationId;

        problemDetails.Extensions["timestamp"] =
            DateTime.UtcNow;

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken
        );

        return true;
    }
}