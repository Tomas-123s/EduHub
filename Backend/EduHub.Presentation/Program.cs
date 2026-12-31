using System.Text;
using System.Threading.RateLimiting;
using EduHub.Business;
using EduHub.Data;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicyName = "EduHubCors";

// Database connection factory (set ConnectionStrings:EduHub via User Secrets or environment variables).
builder.Services.AddSingleton(serviceProvider =>
{
    IConfiguration configuration = serviceProvider.GetRequiredService<IConfiguration>();
    string connectionString = configuration.GetConnectionString("EduHub") ?? string.Empty;
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "ConnectionStrings:EduHub is not configured. Set it using dotnet user-secrets or environment variables.");
    }

    return new DatabaseConnectionFactory(connectionString);
});

// JWT settings and token generator.
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.AddSingleton<JwtTokenService>();

// Email settings and SMTP sender (set Email:Password in User Secrets, never in source control).
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.AddSingleton<SmtpEmailSender>();

// Business layer services.
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<RefreshTokenService>();
builder.Services.AddScoped<EmailVerificationService>();
builder.Services.AddScoped<AuthorizationService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<AccountInvitationService>();
builder.Services.AddScoped<RoleManagementService>();
builder.Services.AddScoped<StudyYearService>();
builder.Services.AddScoped<AcademicYearService>();
builder.Services.AddScoped<StudentPromotionService>();
builder.Services.AddScoped<TeacherSpaceService>();
builder.Services.AddScoped<TeacherTeachingProfileService>();
builder.Services.AddScoped<SpaceMembershipService>();
builder.Services.AddScoped<StudentTrackingService>();
builder.Services.AddScoped<SpaceBlockingService>();
builder.Services.AddScoped<TeacherPlanService>();
builder.Services.AddScoped<TeacherPlanDiscountService>();
builder.Services.AddScoped<TeacherSubscriptionService>();
builder.Services.AddScoped<TeacherSubscriptionPaymentService>();
builder.Services.AddScoped<QuotaService>();
builder.Services.AddScoped<CourseService>();
builder.Services.AddScoped<CourseContentService>();
builder.Services.AddScoped<VideoService>();
builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<DiscountService>();
builder.Services.AddScoped<CommissionSettingService>();
builder.Services.AddScoped<CommissionBillingService>();
builder.Services.AddScoped<CommissionSettlementService>();
builder.Services.AddScoped<PlatformFeeService>();
builder.Services.AddScoped<TeacherUsageStatementService>();
builder.Services.AddScoped<OfflineCouponService>();
builder.Services.AddScoped<TeacherPaymentAccountService>();
builder.Services.AddHttpClient<PaymobIntentionService>();
builder.Services.AddSingleton<PaymobWebhookVerifier>();
builder.Services.AddScoped<CoursePaymentService>();
builder.Services.AddScoped<PreservationService>();
builder.Services.AddScoped<AssessmentService>();
builder.Services.AddScoped<AssessmentSectionGateService>();
builder.Services.AddScoped<AssessmentQuestionService>();
builder.Services.AddScoped<AssessmentAttemptService>();
builder.Services.AddScoped<TeacherPostService>();
builder.Services.AddScoped<ReceiptImageCleanupService>();

// Presentation helpers, in-memory cache, adaptive load monitor, login lockout, monitoring, auditing, & cleanup worker.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<AppCacheHelper>();
builder.Services.AddSingleton<AdaptiveLoadMonitor>();
builder.Services.AddSingleton<LoginLockoutService>();
builder.Services.AddSingleton<AppMonitoringMetrics>();
builder.Services.AddSingleton<AuditLogger>();
builder.Services.AddScoped<ApiAccessHelper>();
builder.Services.AddHostedService<ReceiptImageCleanupWorker>();

// Forward real client IP headers when running behind a reverse proxy (Nginx / Cloudflare / Load Balancer).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// Rate limiting:
// 1. Global Rate Limiting: server-wide sliding-window cap chained with per-user (person_id) / per-IP limiters.
// 2. Adaptive Rate Limiting: limits automatically scale down under high concurrent load via AdaptiveLoadMonitor.
// 3. Sliding Window: used across all policies to avoid boundary burst spikes.
// 4. Don't Leak Limits: generic 429 response with no internal limits, remaining counts, window sizes, or Retry-After leaks.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        // Intentionally omit X-RateLimit-* and Retry-After headers and exact quota details so limits are not leaked.
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "تم تجاوز الحد المسموح من الطلبات. حاول مرة أخرى بعد قليل." },
            cancellationToken);
    };

    PartitionedRateLimiter<HttpContext> systemWideLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        AdaptiveLoadMonitor loadMonitor = httpContext.RequestServices.GetRequiredService<AdaptiveLoadMonitor>();
        int adaptiveLimit = loadMonitor.GetAdaptiveLimit(1000);

        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: "global:system",
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = adaptiveLimit,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });

    PartitionedRateLimiter<HttpContext> perIdentityLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        AdaptiveLoadMonitor loadMonitor = httpContext.RequestServices.GetRequiredService<AdaptiveLoadMonitor>();

        // Use person_id claim from JWT for authenticated users so students on the same Wi-Fi don't block each other.
        string? personId = httpContext.User.Identity?.IsAuthenticated == true
            ? httpContext.User.FindFirst("person_id")?.Value
              ?? httpContext.User.FindFirst("sub")?.Value
              ?? httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            : null;

        if (!string.IsNullOrWhiteSpace(personId))
        {
            return RateLimitPartition.GetSlidingWindowLimiter(
                partitionKey: $"user:{personId}",
                factory: _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = loadMonitor.GetAdaptiveLimit(100),
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                });
        }

        string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: $"ip:{clientIp}",
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = loadMonitor.GetAdaptiveLimit(60),
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });

    options.GlobalLimiter = PartitionedRateLimiter.CreateChained(systemWideLimiter, perIdentityLimiter);

    options.AddPolicy(RateLimitPolicies.AuthByIp, httpContext =>
    {
        AdaptiveLoadMonitor loadMonitor = httpContext.RequestServices.GetRequiredService<AdaptiveLoadMonitor>();
        string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: $"auth-ip:{clientIp}",
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = loadMonitor.GetAdaptiveLimit(10),
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });

    options.AddPolicy(RateLimitPolicies.OtpByIp, httpContext =>
    {
        AdaptiveLoadMonitor loadMonitor = httpContext.RequestServices.GetRequiredService<AdaptiveLoadMonitor>();
        string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: $"otp-ip:{clientIp}",
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = loadMonitor.GetAdaptiveLimit(5),
                Window = TimeSpan.FromMinutes(10),
                SegmentsPerWindow = 5,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});

// Controllers.
builder.Services.AddControllers();

// HTTPS redirection configuration.
int? httpsPort = builder.Configuration.GetValue<int?>("HttpsRedirection:HttpsPort");
builder.Services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = StatusCodes.Status307TemporaryRedirect;
    if (httpsPort is > 0)
    {
        options.HttpsPort = httpsPort;
    }
});

// CORS configuration for React frontend origins.
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

// JWT Bearer authentication.
JwtSettings jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? new JwtSettings();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwtSettings.SigningKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    AdaptiveLoadMonitor loadMonitor = context.RequestServices.GetRequiredService<AdaptiveLoadMonitor>();
    loadMonitor.Enter();
    try
    {
        await next();
    }
    finally
    {
        loadMonitor.Exit();
    }
});
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ApiExceptionMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseCors(CorsPolicyName);

// Local Vite uses the HTTP API URL, so keep development requests on HTTP.
// Production continues to redirect to HTTPS.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
// Must run AFTER UseAuthentication() so authenticated requests are partitioned by JWT PersonId, not IP.
app.UseRateLimiter();
app.UseAuthorization();

app.MapGet("/health", async (DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken) =>
{
    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        await using Microsoft.Data.SqlClient.SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using Microsoft.Data.SqlClient.SqlCommand command = new("SELECT 1;", connection);
        await command.ExecuteScalarAsync(cancellationToken);
        sw.Stop();

        return Results.Ok(new
        {
            status = "ok",
            database = "connected",
            dbLatencyMs = sw.ElapsedMilliseconds,
            timestampUtc = DateTime.UtcNow
        });
    }
    catch
    {
        sw.Stop();
        return Results.Json(new
        {
            status = "degraded",
            database = "unavailable",
            dbLatencyMs = sw.ElapsedMilliseconds,
            timestampUtc = DateTime.UtcNow
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
   .AllowAnonymous()
   .DisableRateLimiting();

app.MapControllers();

app.Run();
