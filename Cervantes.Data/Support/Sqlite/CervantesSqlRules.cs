namespace Cervantes.Data.Support.Sqlite;

/// <summary>
/// Builds the SQL text of the CHECK constraints in <c>CervantesContext</c>. They live in one place so the
/// rules read the same everywhere and are built from the same code lists C# validation uses.
/// </summary>
internal static class CervantesSqlRules
{
    // SQLite's trim() only removes spaces unless told otherwise; tabs and line breaks are listed explicitly.
    private const string BlankCharacters = "' ' || char(9) || char(10) || char(13)";

    /// <summary>The column holds one of the given codes (NULL fails: NULL IN (...) is not true).</summary>
    public static string OneOf(string column, IEnumerable<string> codes) =>
        $"\"{column}\" IN ({string.Join(", ", codes.Select(code => $"'{code}'"))})";

    /// <summary>Text with at least one character that is not a space, tab or line break.</summary>
    public static string NotBlank(string column) =>
        $"typeof(\"{column}\") = 'text' AND length(trim(\"{column}\", {BlankCharacters})) > 0";

    /// <summary>Not blank, with no leading/trailing space and no tab or line break anywhere.</summary>
    public static string Trimmed(string column) =>
        $"{NotBlank(column)} AND \"{column}\" = trim(\"{column}\") " +
        $"AND instr(\"{column}\", char(9)) = 0 AND instr(\"{column}\", char(10)) = 0 AND instr(\"{column}\", char(13)) = 0";

    public static string NullOrNotBlank(string column) =>
        $"\"{column}\" IS NULL OR ({NotBlank(column)})";

    public static string NullOrBlob(string column) =>
        $"\"{column}\" IS NULL OR (typeof(\"{column}\") = 'blob' AND length(\"{column}\") > 0)";
}
