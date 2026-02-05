namespace Orbita.Web.Models;

public class UsageViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public List<UsageMonthRow> Months { get; set; } = [];
}
