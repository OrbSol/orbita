namespace Orbita.Web.Models;

public class UsageMonthRow
{
    public int Year { get; set; }
    public int Month { get; set; }
    public long CharactersTranslated { get; set; }
    public int TranslationCount { get; set; }
    public long CharactersFromPlan { get; set; }
    public long CharactersFromCredits { get; set; }
    public string MonthLabel => new DateTime(Year, Month, 1).ToString("MMMM yyyy");
}
