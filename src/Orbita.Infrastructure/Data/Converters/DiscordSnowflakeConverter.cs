using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Orbita.Infrastructure.Data.Converters;

public class DiscordSnowflakeConverter : ValueConverter<ulong, decimal>
{
    public DiscordSnowflakeConverter()
        : base(
            v => (decimal)v,
            v => (ulong)v)
    {
    }
}
