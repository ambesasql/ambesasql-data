using System.Collections;
using System.Collections.ObjectModel;
using System.Text.Json;
using AmbesaSql.Data.Reading;

namespace AmbesaSql.Data;

/// <summary>
/// The results of a command, read by blocks, never whole in memory: one result per
/// statement that gives rows, with NextResult. Its columns, with their types, are the ones of its STATEMENT, also without rows; GetValue gives the .NET type of each one, and an ITEM, an ARRAY or a
/// JSON column is its JSON text with GetString, and an object with GetFieldValue. Closing it before its end reads and drops the rest.
/// </summary>
public sealed class AmbesaSqlDataReader : DbDataReader, IDbColumnSchemaGenerator
{
    private readonly ReaderCursor Cursor;
    private readonly AmbesaSqlConnection? ConnectionToClose;

    internal AmbesaSqlDataReader(ReaderCursor cursor, AmbesaSqlConnection? connectionToClose)
    {
        Cursor = cursor;
        ConnectionToClose = connectionToClose;
    }

    public override int Depth => 0;

    public override int FieldCount => Cursor.Columns.Count;

    public override bool HasRows => Cursor.HasRows;

    public override bool IsClosed => Cursor.IsClosed;

    public override int RecordsAffected => Cursor.RecordsAffected;

    /// <summary>Whether the reader is on a result with rows, which it never is in a script without any statement that gives rows.</summary>
    public bool IsOnAResult => Cursor.IsOnAResult;

    /// <summary>The current row converted whole, as QueryAsync converts each row, with the options of the caller or the ones of the engine for its keys.</summary>
    public T RowAs<T>(JsonSerializerOptions? options) => SqlRowsConverter.RowOf<T>(Cursor.Row, options ?? Cursor.Options);

    public override object this[int ordinal] => GetValue(ordinal);

    public override object this[string name] => GetValue(GetOrdinal(name));

    public override bool Read() => Synchronously.Wait(ReadAsync(CancellationToken.None));

    public override Task<bool> ReadAsync(CancellationToken cancellationToken) => Cursor.ReadAsync(cancellationToken);

    public override bool NextResult() => Synchronously.Wait(NextResultAsync(CancellationToken.None));

    public override Task<bool> NextResultAsync(CancellationToken cancellationToken) => Cursor.NextResultAsync(cancellationToken);

    public override void Close() => Synchronously.Wait(CloseAsync());

    public override async Task CloseAsync()
    {
        try
        {
            await Cursor.CloseAsync();
        }
        finally
        {
            if(ConnectionToClose is not null)
                await ConnectionToClose.CloseAsync();
        }
    }

    public override ValueTask DisposeAsync() => new ValueTask(CloseAsync());

    public override string GetName(int ordinal) => Cursor.Columns.NameAt(ordinal);

    public override int GetOrdinal(string name) => Cursor.Columns.OrdinalOf(name);

    public override Type GetFieldType(int ordinal) => Cursor.Columns.TypeAt(ordinal);

    public override string GetDataTypeName(int ordinal) => Cursor.Columns.DataTypeNameAt(ordinal);

    public override object GetValue(int ordinal) =>
        IsJsonColumn(ordinal) && !IsDBNull(ordinal) ? GetString(ordinal) : ValuesOfTheirType.ValueOf(ValueAt(ordinal), GetFieldType(ordinal), GetName(ordinal));

    // A JSON column holds any JSON value, so its text is always its JSON: "abc" keeps its quotes, as an object or a list keeps its braces.
    private bool IsJsonColumn(int ordinal) => GetDataTypeName(ordinal) == "JSON";

    public override int GetValues(object[] values)
    {
        int count = Math.Min(values.Length, FieldCount);
        for(int ordinal = 0; ordinal < count; ordinal++)
            values[ordinal] = GetValue(ordinal);
        return count;
    }

    public override bool IsDBNull(int ordinal) => ColumnValues.IsNull(ValueAt(ordinal));

    public override string GetString(int ordinal) =>
        IsJsonColumn(ordinal) ? ValuesOfTheirType.JsonTextOf(ValueAt(ordinal), GetName(ordinal))
            : GetFieldType(ordinal) == typeof(string) ?ValuesOfTheirType.TextOf(ValueAt(ordinal), GetName(ordinal)) : ColumnValues.StringOf(ValueAt(ordinal), GetName(ordinal));

    public override bool GetBoolean(int ordinal) => ColumnValues.BooleanOf(ValueAt(ordinal), GetName(ordinal));

    public override byte GetByte(int ordinal) => TypedColumnValues.ByteOf(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override short GetInt16(int ordinal) => TypedColumnValues.Int16Of(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override int GetInt32(int ordinal) => TypedColumnValues.Int32Of(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override long GetInt64(int ordinal) => TypedColumnValues.Int64Of(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override decimal GetDecimal(int ordinal) => TypedColumnValues.DecimalOf(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override double GetDouble(int ordinal) => TypedColumnValues.DoubleOf(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override float GetFloat(int ordinal) => (float)GetDouble(ordinal);

    public override DateTime GetDateTime(int ordinal) => TypedColumnValues.DateTimeOf(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override Guid GetGuid(int ordinal) => TypedColumnValues.GuidOf(ValueOrKeyAt(ordinal), GetName(ordinal));

    public override char GetChar(int ordinal) => TypedColumnValues.CharOf(ValueAt(ordinal), GetName(ordinal));

    public override T GetFieldValue<T>(int ordinal) =>
        typeof(T) == typeof(object) && !IsDBNull(ordinal) ? (T)GetValue(ordinal)
            : typeof(T) == typeof(string) && !IsDBNull(ordinal) ? (T)(object)GetString(ordinal)
            : ColumnValues.FieldValueOf<T>(ValueAt(ordinal), GetName(ordinal), Cursor.Options);

    /// <summary>Each column with its engine type, whether it may be NULL and the decimals of a NUMBER:d.</summary>
    public ReadOnlyCollection<DbColumn> GetColumnSchema() =>
        Cursor.Columns.All.Select((column, ordinal) => (DbColumn)new AmbesaSqlDbColumn(column, ordinal)).ToList().AsReadOnly();

    public override DataTable GetSchemaTable() => ReaderSchemaTable.Of(GetColumnSchema());

    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) =>
        CopiedPart(TypedColumnValues.BytesOf(ValueAt(ordinal), GetName(ordinal)), dataOffset, buffer, bufferOffset, length);

    /// <summary>A BLOB decoded in parts from the base64 of the row, valid while the reader is on it.</summary>
    public override Stream GetStream(int ordinal)
    {
        JsonElement value = ColumnValues.Present(ValueAt(ordinal), GetName(ordinal));
        return GetFieldType(ordinal) == typeof(byte[]) && value.ValueKind == JsonValueKind.String ? new Base64ColumnStream(Cursor, value)
            : throw new DatatypeMismatchException($"The column {GetName(ordinal)} is {GetDataTypeName(ordinal)}, and GetStream reads a BLOB column.");
    }

    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) =>
        CopiedPart(GetString(ordinal).ToCharArray(), dataOffset, buffer, bufferOffset, length);

    public override IEnumerator GetEnumerator() => new DbEnumerator(this);

    private JsonElement? ValueAt(int ordinal) => Cursor.Columns.ValueIn(Cursor.Row, ordinal);

    // A foreign key brings the whole related record, and a typed read takes its key; the object of a JSON column is not a record.
    private JsonElement? ValueOrKeyAt(int ordinal) => GetDataTypeName(ordinal) == "ITEM" ? RelatedRecordKey.Of(ValueAt(ordinal)) : ValueAt(ordinal);

    /// <summary>As ADO.NET: without a buffer, the whole length; with one, what was copied from <paramref name="dataOffset"/>.</summary>
    private static long CopiedPart<T>(T[] whole, long dataOffset, T[]? buffer, int bufferOffset, int length)
    {
        long copied = whole.Length;
        if(buffer is not null)
        {
            copied = Math.Max(0, Math.Min(length, whole.Length - dataOffset));
            Array.Copy(whole, dataOffset, buffer, bufferOffset, copied);
        }
        return copied;
    }
}
