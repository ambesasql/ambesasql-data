namespace AmbesaSql.Data.Parameters;

/// <summary>
/// The parameters of a command as the client sends them: a dictionary by their names as written,
/// each value converted to its type when it has one, or null without parameters. Only input; the same name twice is 42P08, as in the engine.
/// </summary>
internal static class ParameterValues
{
    public static Dictionary<string, object?>? Of(AmbesaSqlParameterCollection parameters)
    {
        Dictionary<string, object?>? values = parameters.Count == 0 ? null : new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach(AmbesaSqlParameter parameter in parameters.All)
        {
            if(parameter.Direction != ParameterDirection.Input)
                throw new FeatureNotSupportedException($"The parameter {DisplayName(parameter)} is ParameterDirection.{parameter.Direction}, and AmbesaSQL only takes "
                    + "input parameters; give back values with RETURNING or a SELECT.");
            if(!values!.TryAdd(parameter.ParameterName, ValueOf(parameter)))
                throw new AmbiguousParameterException(parameter.ParameterName);
        }
        return values;
    }

    public static string DisplayName(AmbesaSqlParameter parameter) =>
        parameter.ParameterName.StartsWith('@') ? parameter.ParameterName : "@" + parameter.ParameterName;

    private static object? ValueOf(AmbesaSqlParameter parameter) =>
        parameter.Value is null or DBNull ? null
            : parameter.AmbesaSqlDbType is AmbesaSqlDbType own ? AmbesaSqlDbTypeValues.Of(parameter, own)
            : parameter.ExplicitDbType is DbType type ? DbTypeValues.Of(parameter, type)
            : parameter.Value;
}
