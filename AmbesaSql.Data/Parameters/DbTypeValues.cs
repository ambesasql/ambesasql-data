using System.Globalization;

namespace AmbesaSql.Data.Parameters;

/// <summary>
/// The value of a parameter converted to the .NET type of its DbType: texts to string, the whole
/// numbers to decimal within their range and without decimals, Decimal, Currency and VarNumeric to decimal, Double and Single to double,
/// the dates and times to theirs, Guid to Guid and Binary to byte[]; Object as it is. What does not convert is 42804 naming the parameter.
/// </summary>
internal static class DbTypeValues
{
    private static readonly IReadOnlyDictionary<DbType, (decimal Least, decimal Most)> WholeNumberRanges = new Dictionary<DbType, (decimal Least, decimal Most)>
    {
        [DbType.Byte] = (byte.MinValue, byte.MaxValue),
        [DbType.SByte] = (sbyte.MinValue, sbyte.MaxValue),
        [DbType.Int16] = (short.MinValue, short.MaxValue),
        [DbType.Int32] = (int.MinValue, int.MaxValue),
        [DbType.Int64] = (long.MinValue, long.MaxValue),
        [DbType.UInt16] = (ushort.MinValue, ushort.MaxValue),
        [DbType.UInt32] = (uint.MinValue, uint.MaxValue),
        [DbType.UInt64] = (ulong.MinValue, ulong.MaxValue)
    };

    public static object Of(AmbesaSqlParameter parameter, DbType type)
    {
        object? converted;
        try
        {
            converted = Converted(type, parameter.Value!);
        }
        catch(Exception failed) when (failed is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            converted = null;
        }
        return converted ?? throw Mismatch(parameter, $"DbType.{type}");
    }

    public static DatatypeMismatchException Mismatch(AmbesaSqlParameter parameter, string type) =>
        new DatatypeMismatchException($"The parameter {ParameterValues.DisplayName(parameter)} is {type}, and its value of type {parameter.Value!.GetType().Name} "
            + "does not convert to it.");

    private static object? Converted(DbType type, object value) => type switch
    {
        DbType.AnsiString or DbType.AnsiStringFixedLength or DbType.String or DbType.StringFixedLength or DbType.Xml => Convert.ToString(value, CultureInfo.InvariantCulture),
        DbType.Decimal or DbType.Currency or DbType.VarNumeric => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
        DbType.Double or DbType.Single => Convert.ToDouble(value, CultureInfo.InvariantCulture),
        DbType.Boolean => Convert.ToBoolean(value, CultureInfo.InvariantCulture),
        DbType.Date => DateAndTimeValues.DateOf(value),
        DbType.Time => DateAndTimeValues.TimeOf(value),
        DbType.DateTime or DbType.DateTime2 => DateAndTimeValues.MomentOf(value),
        DbType.DateTimeOffset => DateAndTimeValues.InstantOf(value),
        DbType.Guid => value is Guid guid ? guid : value is string text ? Guid.Parse(text) : value is byte[] { Length: 16 } bytes ? new Guid(bytes) : null,
        DbType.Binary => value as byte[],
        _ when WholeNumberRanges.TryGetValue(type, out (decimal Least, decimal Most) range) => WholeNumberOf(Convert.ToDecimal(value, CultureInfo.InvariantCulture), range),
        _ => value
    };

    private static object? WholeNumberOf(decimal number, (decimal Least, decimal Most) range) =>
        number == decimal.Truncate(number) && number >= range.Least && number <= range.Most ? number : null;
}
