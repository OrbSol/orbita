using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.RateLimiting;
using Orbita.Infrastructure;
using Orbita.Infrastructure.Data;
using Orbita.Web.Authentication;
using Orbita.Web.Filters;
using Orbita.Web.HealthChecks;
using Orbita.Web.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddOrbitaInfrastructure(connectionString, builder.Configuration);

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "Orbita.Session";
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication: Cookie + Discord OAuth (or DevAuth in Development)
var discordClientId = builder.Configuration["Discord:ClientId"];
var discordClientSecret = builder.Configuration["Discord:ClientSecret"];
var hasDiscordOAuth = !string.IsNullOrEmpty(discordClientId) && !string.IsNullOrEmpty(discordClientSecret);

var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    if (hasDiscordOAuth)
        options.DefaultChallengeScheme = "Discord";
    else if (builder.Environment.IsDevelopment())
        options.DefaultChallengeScheme = DevAuthHandler.SchemeName;
})
.AddCookie(options =>
{
    options.Cookie.Name = "Orbita.Auth";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.LoginPath = "/Auth/Login";
});

if (hasDiscordOAuth)
{
    authBuilder.AddOAuth("Discord", options =>
    {
        options.ClientId = discordClientId!;
        options.ClientSecret = discordClientSecret!;
        options.CallbackPath = "/signin-discord";

        options.AuthorizationEndpoint = "https://discord.com/api/oauth2/authorize";
        options.TokenEndpoint = "https://discord.com/api/oauth2/token";
        options.UserInformationEndpoint = "https://discord.com/api/users/@me";

        options.Scope.Add("identify");

        options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "id");
        options.ClaimActions.MapJsonKey(ClaimTypes.Name, "username");

        options.Events = new OAuthEvents
        {
            OnCreatingTicket = async context =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
                response.EnsureSuccessStatusCode();

                var user = await response.Content.ReadFromJsonAsync<JsonElement>();

                context.RunClaimActions(user);

                var discordId = user.GetProperty("id").GetString();
                var username = user.GetProperty("username").GetString();
                var avatar = user.TryGetProperty("avatar", out var avatarProp) ? avatarProp.GetString() : null;
                var avatarUrl = avatar != null
                    ? $"https://cdn.discordapp.com/avatars/{discordId}/{avatar}.png"
                    : null;

                context.Identity!.AddClaim(new Claim("discord_user_id", discordId ?? ""));
                context.Identity!.AddClaim(new Claim("username", username ?? ""));
                if (avatarUrl != null)
                    context.Identity!.AddClaim(new Claim("avatar", avatarUrl));
            }
        };
    });
}
else if (builder.Environment.IsDevelopment())
{
    authBuilder.AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevAuthHandler.SchemeName, _ => { });
}

// API Key auth for Lagrange
authBuilder.AddScheme<AuthenticationSchemeOptions, ApiKeyAuthHandler>("ApiKey", _ => { });

// Authorization policies
var adminUserIds = builder.Configuration.GetSection("Admin:DiscordUserIds").Get<string[]>() ?? [];
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy =>
        policy.RequireAssertion(context =>
        {
            var userId = context.User.FindFirst("discord_user_id")?.Value;
            return userId != null && adminUserIds.Contains(userId);
        }));

    options.AddPolicy("ApiKey", policy =>
        policy.AddAuthenticationSchemes("ApiKey").RequireAuthenticatedUser());
});

// Stripe
Stripe.StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];

// Filters
builder.Services.AddScoped<RequireTenantSelectionFilter>();

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;

    options.AddFixedWindowLimiter("api", opt =>
    {
        opt.PermitLimit = 60;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("webhook", opt =>
    {
        opt.PermitLimit = 10;
        opt.Window = TimeSpan.FromSeconds(1);
        opt.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("anonymous", opt =>
    {
        opt.PermitLimit = 30;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });
});

// Health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<OrbitaDbContext>("database")
    .AddCheck<TranslationProviderHealthCheck>("translation-providers");

var app = builder.Build();

// Debug seed data in Development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await DebugSeedData.SeedAsync(db, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error seeding debug data.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseSession();
app.UseAuthorization();

// Middleware
app.UseMiddleware<ExceptionLoggingMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseRateLimiter();

// Health endpoint
app.MapHealthChecks("/health");

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
