using System.Text;
using EduHub.Business;
using EduHub.Data;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
builder.Services.AddScoped<AssessmentQuestionService>();
builder.Services.AddScoped<AssessmentAttemptService>();
builder.Services.AddScoped<TeacherPostService>();
builder.Services.AddScoped<ReceiptImageCleanupService>();

// Presentation helpers, in-memory cache, & background cleanup worker.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<AppCacheHelper>();
builder.Services.AddScoped<ApiAccessHelper>();
builder.Services.AddHostedService<ReceiptImageCleanupWorker>();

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
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok", timestampUtc = DateTime.UtcNow }))
   .AllowAnonymous();

app.MapControllers();

app.Run();
