namespace AmbesaSql.Data.Schema;

/// <summary>
/// A collection of GetSchema: the view of INFORMATION_SCHEMA it reads, or none for the common ones
/// of ADO.NET, its restrictions in order, which are columns of that view, and how many parts the name of one of its objects has.
/// </summary>
internal sealed class SchemaCollection(string name, string? view, IReadOnlyList<string> restrictions, int identifierParts)
{
    public string Name { get; } = name;

    public string? View { get; } = view;

    public IReadOnlyList<string> Restrictions { get; } = restrictions;

    public int IdentifierParts { get; } = identifierParts;
}
