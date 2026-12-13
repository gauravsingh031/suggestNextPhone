using Microsoft.EntityFrameworkCore;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Services;
using Nivora.PhoneAdvisor.Infrastructure.Persistence;
using Nivora.PhoneAdvisor.Infrastructure.Repositories;
using Nivora.PhoneAdvisor.Infrastructure.Providers;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("fixed", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddCors(options =>
{
    var allowedOrigins = (builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5173")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    options.AddPolicy("WebApp", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 1_048_576;
});
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 1_048_576;
});

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=localhost;Port=5432;Database=nivora;Username=nivora;Password=nivora_dev_password";

builder.Services.AddDbContext<PhoneAdvisorDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddScoped<ISmartphoneRepository, SmartphoneRepository>();
builder.Services.AddScoped<ISmartphoneService, SmartphoneService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddHttpClient("YouTube", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient("Gemini", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<IReviewProvider, YouTubeReviewProvider>();
builder.Services.AddScoped<IReviewAnalysisService, RuleBasedAnalysisProvider>();
builder.Services.AddScoped<IAiAnalysisProvider, GeminiAnalysisProvider>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(sp => new GeminiRateLimiter(
    builder.Configuration.GetValue("Gemini:MaxRequestsPerMinute", 10)));
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IRecommendationHistoryRepository, RecommendationHistoryRepository>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IExtensionService, ExtensionService>();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            error = "internal_error",
            message = "An unexpected error occurred."
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("WebApp");
app.UseRateLimiter();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers().RequireRateLimiting("fixed");
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "Nivora.PhoneAdvisor.Api",
    timestamp = DateTimeOffset.UtcNow
})).RequireRateLimiting("fixed");

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<PhoneAdvisorDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();
