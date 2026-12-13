using LeaseManager.Api.Data;
using LeaseManager.Api.Extensions;
using LeaseManager.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;


var envPath = Path.GetFullPath(
    Path.Combine(AppContext.BaseDirectory, "../../../../.env")
);

if (File.Exists(envPath))
{
    DotNetEnv.Env.NoClobber().Load(envPath);
}

var builder = WebApplication.CreateBuilder(args);


builder.Logging.ClearProviders();

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});


var databaseHost =
    builder.Configuration["MSSQL_HOST"] ?? "127.0.0.1";

var databasePort =
    builder.Configuration["MSSQL_PORT"] ?? "1433";

var databaseName =
    builder.Configuration["MSSQL_DATABASE"] ?? "LeaseManagerDb";

var databasePassword =
    builder.Configuration["MSSQL_SA_PASSWORD"];

if (string.IsNullOrWhiteSpace(databasePassword))
{
    throw new InvalidOperationException(
        "Missing MSSQL_SA_PASSWORD environment variable."
    );
}

var connectionStringBuilder = new SqlConnectionStringBuilder
{
    DataSource = $"{databaseHost},{databasePort}",
    InitialCatalog = databaseName,
    UserID = "sa",
    Password = databasePassword,
    Encrypt = true,
    TrustServerCertificate = true,
    ConnectTimeout = 10
};


builder.Services.AddDbContext<LeaseManagerDbContext>(
    (serviceProvider, options) =>
    {
        var configuration =
            serviceProvider.GetRequiredService<IConfiguration>();

        options.UseSqlServer(
            connectionStringBuilder.ConnectionString,
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null
                );
            }
        );

        options.UseSeeding((context, _) =>
        {
            DatabaseSeeder.Seed(
                (LeaseManagerDbContext)context,
                configuration
            );
        });
    }
);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails = new ValidationProblemDetails(
                context.ModelState
            )
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Błąd walidacji danych",
                Detail = "Sprawdź poprawność przesłanych danych.",
                Instance = context.HttpContext.Request.Path,
                Type = "about:blank"
            };

            problemDetails.Extensions["correlationId"] =
                context.HttpContext.Items["CorrelationId"]
                ?? context.HttpContext.TraceIdentifier;

            problemDetails.Extensions["timestamp"] =
                DateTime.UtcNow;

            return new BadRequestObjectResult(problemDetails)
            {
                ContentTypes =
                {
                    "application/problem+json"
                }
            };
        };
    });



builder.Services.AddOpenApi();


builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        var problem = context.ProblemDetails;

        problem.Instance ??=
            context.HttpContext.Request.Path;

        problem.Extensions["correlationId"] =
            context.HttpContext.Items["CorrelationId"]
            ?? context.HttpContext.TraceIdentifier;

        problem.Extensions["timestamp"] =
            DateTime.UtcNow;

        if (problem.Status == 401 &&
            problem.Detail is null)
        {
            problem.Title = "Brak uwierzytelnienia";

            problem.Detail =
                "Zaloguj się lub odśwież sesję.";
        }

        if (problem.Status == 403 &&
            problem.Detail is null)
        {
            problem.Title = "Brak uprawnień";

            problem.Detail =
                "Nie posiadasz uprawnień do wykonania tej operacji.";
        }

        if (problem.Status == 404 &&
            problem.Detail is null)
        {
            problem.Title = "Nie znaleziono zasobu";

            problem.Detail =
                "Podany adres nie istnieje.";
        }

        if (problem.Status == 405 &&
            problem.Detail is null)
        {
            problem.Title = "Niedozwolona metoda HTTP";

            problem.Detail =
                "Endpoint nie obsługuje podanej metody HTTP.";
        }
    };
});



builder.Services.AddHealthChecks()
    .AddDbContextCheck<LeaseManagerDbContext>("sqlserver");

// JWT AUTHENTICATION AND AUTHORIZATION

builder.Services.AddJwtAuthentication(
    builder.Configuration
);

var app = builder.Build();

// DATABASE MIGRATIONS AND SEED

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<LeaseManagerDbContext>();

    var logger = scope.ServiceProvider
        .GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation(
            "Starting database migration and initialization."
        );

        dbContext.Database.Migrate();

        logger.LogInformation(
            "Database migration and initialization completed."
        );
    }
    catch (Exception exception)
    {
        logger.LogCritical(
            exception,
            "Database initialization failed."
        );

        throw;
    }
}

// HTTP 

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseExceptionHandler();

app.UseStatusCodePages();

// ENDPOINTS

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapGet("/api/debug/error", (Func<IResult>)(() =>
    {
        throw new InvalidOperationException(
            "Controlled exception for testing global error handling."
        );
    }))
    .AllowAnonymous()
    .ExcludeFromDescription();
}

// AUTHENTICATION AND AUTHORIZATION

app.UseAuthentication();

app.UseAuthorization();

// LOC FRONTEND

if (app.Environment.IsDevelopment())
{
    var frontendPath = Path.GetFullPath(
        Path.Combine(
            app.Environment.ContentRootPath,
            "..",
            "frontend"
        )
    );

    if (Directory.Exists(frontendPath))
    {
        var files =
            new Microsoft.Extensions.FileProviders
                .PhysicalFileProvider(frontendPath);

        app.Lifetime.ApplicationStopped.Register(
            files.Dispose
        );

        app.UseDefaultFiles(
            new DefaultFilesOptions
            {
                FileProvider = files
            }
        );

        app.UseStaticFiles(
            new StaticFileOptions
            {
                FileProvider = files
            }
        );
    }
}
// ENDPOINTS

app.MapControllers();

app.MapHealthChecks("/health")
    .AllowAnonymous();

// APPLICATION START

app.Run();

public partial class Program
{
}