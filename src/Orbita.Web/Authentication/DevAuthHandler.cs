using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Orbita.Web.Authentication;

public class DevAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "DevAuth";

    public DevAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "000000000000000001"),
            new Claim(ClaimTypes.Name, "DevUser"),
            new Claim("discord_user_id", "000000000000000001"),
            new Claim("username", "DevUser"),
            new Claim("avatar", "https://cdn.discordapp.com/embed/avatars/0.png")
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        // Auto-sign in with dev credentials and redirect
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "000000000000000001"),
            new Claim(ClaimTypes.Name, "DevUser"),
            new Claim("discord_user_id", "000000000000000001"),
            new Claim("username", "DevUser"),
            new Claim("avatar", "https://cdn.discordapp.com/embed/avatars/0.png")
        };

        var identity = new ClaimsIdentity(claims, "Cookies");
        var principal = new ClaimsPrincipal(identity);

        await Context.SignInAsync(
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
            principal);

        var redirectUri = properties.RedirectUri ?? "/";
        Response.Redirect(redirectUri);
    }
}
