using System.Collections;

namespace AmbesaSql.Data;

/// <summary>
/// The parameters of a command. A name is found with or without its @ and without telling capitals
/// apart, as the engine reads them; what is not an <see cref="AmbesaSqlParameter"/> is <see cref="DatatypeMismatchException"/>.
/// </summary>
public sealed class AmbesaSqlParameterCollection : DbParameterCollection
{
    private readonly List<AmbesaSqlParameter> Items = new List<AmbesaSqlParameter>();

    public override int Count => Items.Count;

    public override object SyncRoot => ((ICollection)Items).SyncRoot;

    public new AmbesaSqlParameter this[int index] { get => Items[index]; set => Items[index] = value; }

    public new AmbesaSqlParameter this[string parameterName] { get => Items[Found(parameterName)]; set => Items[Found(parameterName)] = value; }

    internal IReadOnlyList<AmbesaSqlParameter> All => Items;

    public AmbesaSqlParameter Add(AmbesaSqlParameter parameter)
    {
        Items.Add(parameter);
        return parameter;
    }

    public AmbesaSqlParameter AddWithValue(string parameterName, object? value) => Add(new AmbesaSqlParameter(parameterName, value));

    public override int Add(object value)
    {
        Items.Add(ParameterOf(value));
        return Items.Count - 1;
    }

    public override void AddRange(Array values)
    {
        foreach(object value in values)
            Add(value);
    }

    public override void Clear() => Items.Clear();

    public override bool Contains(object value) => value is AmbesaSqlParameter parameter && Items.Contains(parameter);

    public override bool Contains(string value) => IndexOf(value) >= 0;

    public override void CopyTo(Array array, int index) => ((ICollection)Items).CopyTo(array, index);

    public override IEnumerator GetEnumerator() => Items.GetEnumerator();

    public override int IndexOf(object value) => value is AmbesaSqlParameter parameter ? Items.IndexOf(parameter) : -1;

    public override int IndexOf(string parameterName) => Items.FindIndex(parameter => SameName(parameter.ParameterName, parameterName));

    public override void Insert(int index, object value) => Items.Insert(index, ParameterOf(value));

    public override void Remove(object value) => Items.Remove(ParameterOf(value));

    public override void RemoveAt(int index) => Items.RemoveAt(index);

    public override void RemoveAt(string parameterName) => Items.RemoveAt(Found(parameterName));

    protected override DbParameter GetParameter(int index) => Items[index];

    protected override DbParameter GetParameter(string parameterName) => Items[Found(parameterName)];

    protected override void SetParameter(int index, DbParameter value) => Items[index] = ParameterOf(value);

    protected override void SetParameter(string parameterName, DbParameter value) => Items[Found(parameterName)] = ParameterOf(value);

    private int Found(string parameterName)
    {
        int index = IndexOf(parameterName);
        return index >= 0 ? index : throw new InvalidArgumentValueException("Parameters", $"the command has no parameter {parameterName}.");
    }

    private static bool SameName(string first, string second) =>
        string.Equals(first.TrimStart('@'), (second ?? string.Empty).TrimStart('@'), StringComparison.OrdinalIgnoreCase);

    private static AmbesaSqlParameter ParameterOf(object value) =>
        value as AmbesaSqlParameter ?? throw new DatatypeMismatchException($"The parameters of an AmbesaSqlCommand are AmbesaSqlParameter, and this one is {value?.GetType().Name ?? "null"}.");
}
