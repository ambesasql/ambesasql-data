using System.Diagnostics.CodeAnalysis;

namespace AmbesaSql.Data;

/// <summary>
/// A @name of the engine, with or without its @. Without a type its value goes as it is,
/// typed by the protocol; with a <see cref="DbType"/>, or an <see cref="AmbesaSqlDbType"/>, it is converted to that type first. Only input.
/// </summary>
public sealed class AmbesaSqlParameter : DbParameter
{
    private DbType? WrittenDbType;
    private AmbesaSqlDbType? WrittenAmbesaSqlDbType;
    private string Name = string.Empty;
    private string Source = string.Empty;

    public AmbesaSqlParameter()
    {
    }

    public AmbesaSqlParameter(string parameterName, object? value)
    {
        ParameterName = parameterName;
        Value = value;
    }

    public AmbesaSqlParameter(string parameterName, DbType dbType)
    {
        ParameterName = parameterName;
        DbType = dbType;
    }

    public AmbesaSqlParameter(string parameterName, AmbesaSqlDbType ambesaSqlDbType)
    {
        ParameterName = parameterName;
        AmbesaSqlDbType = ambesaSqlDbType;
    }

    /// <summary>The DbType given, or Object without one, whose value goes as it is.</summary>
    public override DbType DbType
    {
        get => WrittenDbType ?? DbType.Object;
        set
        {
            WrittenDbType = value;
            WrittenAmbesaSqlDbType = null;
        }
    }

    /// <summary>The type of AmbesaSQL given, which goes before <see cref="DbType"/>; setting DbType removes it.</summary>
    public AmbesaSqlDbType? AmbesaSqlDbType
    {
        get => WrittenAmbesaSqlDbType;
        set => WrittenAmbesaSqlDbType = value;
    }

    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    public override bool IsNullable { get; set; }

    [AllowNull]
    public override string ParameterName { get => Name; set => Name = value ?? string.Empty; }

    public override int Size { get; set; }

    [AllowNull]
    public override string SourceColumn { get => Source; set => Source = value ?? string.Empty; }

    public override bool SourceColumnNullMapping { get; set; }

    public override object? Value { get; set; }

    /// <summary>The DbType written by the program, or null when its value goes as it is.</summary>
    internal DbType? ExplicitDbType => WrittenDbType;

    public override void ResetDbType()
    {
        WrittenDbType = null;
        WrittenAmbesaSqlDbType = null;
    }
}
