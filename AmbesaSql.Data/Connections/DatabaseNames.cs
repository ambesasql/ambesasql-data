namespace AmbesaSql.Data.Connections;

/// <summary>
/// The name of ChangeDatabase, which goes inside USE, so it must be an identifier of the engine before anything is sent: 1 to 128 letters,
/// digits 0-9 or underscores, starting with a letter or an underscore; otherwise <see cref="InvalidIdentifierException"/> (42602).
/// </summary>
internal static class DatabaseNames
{
    private const int MAX_LENGTH = 128;

    public static string Checked(string databaseName)
    {
        string name = databaseName ?? string.Empty;
        bool valid = name.Length > 0 && name.Length <= MAX_LENGTH && (char.IsLetter(name[0]) || name[0] == '_')
            && name.All(character => char.IsLetter(character) || char.IsAsciiDigit(character) || character == '_');
        return valid ? name : throw new InvalidIdentifierException(name);
    }
}
