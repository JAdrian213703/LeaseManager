using System.Diagnostics;

namespace LeaseManager.Api.Middleware;

public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;

    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public const string HeaderName = "X-Correlation-ID";

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var incomingId = context.Request
            .Headers[HeaderName]
            .FirstOrDefault();

        var correlationId = Guid.TryParse(
            incomingId,
            out var parsedId
        )
            ? parsedId.ToString("N")
            : Guid.NewGuid().ToString("N");

        // Przechowywanie identyfikatora żądania
        context.Items["CorrelationId"] = correlationId;

        // Dodanie identyfikatora do odpowiedzi HTTP
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;

            return Task.CompletedTask;
        });

        // Dodanie identyfikatora do zakresu logowania
        using var scope = _logger.BeginScope(
            new Dictionary<string, object>
            {
                ["CorrelationId"] = correlationId
            }
        );

        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "HTTP request started: {Method} {Path}",
            context.Request.Method,
            context.Request.Path
        );

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            _logger.LogInformation(
                "HTTP request completed: {Method} {Path} " +
                "StatusCode: {StatusCode} " +
                "ElapsedMilliseconds: {ElapsedMilliseconds}",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds
            );
        }
    }
}