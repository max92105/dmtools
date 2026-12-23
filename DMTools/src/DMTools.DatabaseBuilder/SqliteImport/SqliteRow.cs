using System.Globalization;
using Microsoft.Data.Sqlite;

namespace DMTools.DatabaseBuilder.SqliteImport;

/// <summary>The current row of a table of the old SQLite database, read by column name.</summary>
internal sealed class SqliteRow(SqliteDataReader reader)
{
    public Guid GuidOf(string column) => Guid.Parse(TextOf(column));

    public string TextOf(string column) => Convert.ToString(reader[column], CultureInfo.InvariantCulture) ?? "";

    /// <summary>The text, or empty when the value is null.</summary>
    public string OptionalTextOf(string column) => IsNull(column) ? "" : TextOf(column);

    public int IntOf(string column) => Convert.ToInt32(reader[column], CultureInfo.InvariantCulture);

    /// <summary>The number, or <paramref name="fallback"/> when the column is missing (older databases) or null.</summary>
    public int IntOr(string column, int fallback) => IsMissingOrNull(column) ? fallback : IntOf(column);

    public decimal DecimalOf(string column) => Convert.ToDecimal(reader[column], CultureInfo.InvariantCulture);

    public bool BoolOf(string column) => Convert.ToBoolean(reader[column], CultureInfo.InvariantCulture);

    /// <summary>The flag, or false when the column is missing (older databases) or null.</summary>
    public bool BoolOrFalse(string column) => !IsMissingOrNull(column) && BoolOf(column);

    private bool IsNull(string column) => reader[column] is DBNull;

    private bool IsMissingOrNull(string column) => !HasColumn(column) || IsNull(column);

    private bool HasColumn(string column) =>
        Enumerable.Range(0, reader.FieldCount).Any(index => reader.GetName(index).Equals(column, StringComparison.OrdinalIgnoreCase));
}
