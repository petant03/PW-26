using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Crm.Data.Conversions;

/// <summary>
/// SQLite non confronta né ordina <see cref="DateTimeOffset"/> in SQL: si salvano i tick UTC come intero.
/// L'offset originale non si conserva (tutto il sistema lavora in UTC).
/// </summary>
public sealed class DateTimeOffsetToUtcTicksConverter()
    : ValueConverter<DateTimeOffset, long>(
        value => value.UtcTicks,
        ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
