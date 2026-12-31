using System.Globalization;

namespace AmbesaSql.Data.Parameters;

/// <summary>
/// A value converted to the date and time type of its DbType: Date to DateOnly, Time to TimeOnly, DateTime and DateTime2 to DateTime and
/// DateTimeOffset to itself, from those types, a TimeSpan for a time, or their ISO 8601 text; null for anything else.
/// A moment without an offset stays without it, so that the engine gives it the zone of the database, never that of the machine.
/// </summary>
internal static class DateAndTimeValues
{
    public static object? DateOf(object value) => value switch
    {
        DateOnly date => date,
        DateTime moment => DateOnly.FromDateTime(moment),
        DateTimeOffset instant => DateOnly.FromDateTime(instant.DateTime),
        string text => DateOnly.Parse(text, CultureInfo.InvariantCulture),
        _ => null
    };

    public static object? TimeOf(object value) => value switch
    {
        TimeOnly time => time,
        TimeSpan span => TimeOnly.FromTimeSpan(span),
        DateTime moment => TimeOnly.FromDateTime(moment),
        string text => TimeOnly.Parse(text, CultureInfo.InvariantCulture),
        _ => null
    };

    public static object? MomentOf(object value) => value switch
    {
        DateTime moment => moment,
        DateOnly date => date.ToDateTime(TimeOnly.MinValue),
        string text => WrittenMomentOf(text),
        _ => null
    };

    public static object? InstantOf(object value) => value switch
    {
        DateTimeOffset instant => instant,
        DateTime { Kind: DateTimeKind.Unspecified } moment => moment,
        DateTime moment => new DateTimeOffset(moment),
        string text => WrittenMomentOf(text),
        _ => null
    };

    private static object WrittenMomentOf(string text)
    {
        DateTime moment = DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        // Without the cast to object, C# would make the DateTime a DateTimeOffset, with the zone of the machine.
        return moment.Kind == DateTimeKind.Unspecified ? (object)moment : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
    }
}
