using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orbita.Infrastructure.Data;
using Orbita.Web.Models;

namespace Orbita.Web.Controllers;

[Authorize]
public class GuildController : Controller
{
    private readonly OrbitaDbContext _db;

    public GuildController(OrbitaDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Select()
    {
        var discordUserIdStr = User.FindFirst("discord_user_id")?.Value;
        if (string.IsNullOrEmpty(discordUserIdStr) || !ulong.TryParse(discordUserIdStr, out var discordUserId))
            return RedirectToAction("Login", "Auth");

        var tenantUsers = await _db.TenantUsers
            .AsNoTracking()
            .Include(tu => tu.Tenant)
            .Where(tu => tu.DiscordUserId == discordUserId && (tu.IsOwner || tu.IsAdmin))
            .ToListAsync();

        var model = new GuildSelectViewModel
        {
            Guilds = tenantUsers.Select(tu => new GuildSelectItem
            {
                TenantId = tu.TenantId,
                GuildName = tu.Tenant.GuildName,
                GuildIconUrl = tu.Tenant.GuildIconUrl,
                IsOwner = tu.IsOwner
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    public IActionResult Select(int tenantId)
    {
        HttpContext.Session.SetString("TenantId", tenantId.ToString());
        return RedirectToAction("Index", "Dashboard");
    }
}
