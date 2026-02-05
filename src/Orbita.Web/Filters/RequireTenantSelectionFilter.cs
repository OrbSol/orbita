using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Orbita.Infrastructure.Data;

namespace Orbita.Web.Filters;

public class RequireTenantSelectionFilter : IAsyncActionFilter
{
    private readonly OrbitaDbContext _db;

    public RequireTenantSelectionFilter(OrbitaDbContext db)
    {
        _db = db;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new RedirectToActionResult("Login", "Auth", null);
            return;
        }

        var tenantIdStr = context.HttpContext.Session.GetString("TenantId");
        if (string.IsNullOrEmpty(tenantIdStr) || !int.TryParse(tenantIdStr, out var tenantId))
        {
            context.Result = new RedirectToActionResult("Select", "Guild", null);
            return;
        }

        var discordUserIdStr = user.FindFirst("discord_user_id")?.Value;
        if (string.IsNullOrEmpty(discordUserIdStr) || !ulong.TryParse(discordUserIdStr, out var discordUserId))
        {
            context.Result = new RedirectToActionResult("Login", "Auth", null);
            return;
        }

        var tenantUser = await _db.TenantUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(tu => tu.TenantId == tenantId && tu.DiscordUserId == discordUserId);

        if (tenantUser == null || (!tenantUser.IsOwner && !tenantUser.IsAdmin))
        {
            context.Result = new RedirectToActionResult("Select", "Guild", null);
            return;
        }

        await next();
    }
}
