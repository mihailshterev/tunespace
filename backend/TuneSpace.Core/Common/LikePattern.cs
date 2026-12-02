namespace TuneSpace.Core.Common;

/// <summary>
/// Helpers for SQL LIKE / ILIKE patterns.
/// </summary>
public static class LikePattern
{
    public const string EscapeCharacter = "\\";

    /// <summary>
    /// Escapes the LIKE wildcards (<c>%</c>, <c>_</c>) so the text only matches itself. Pass
    /// <see cref="EscapeCharacter"/> as the escape character, e.g.
    /// <c>EF.Functions.ILike(column, LikePattern.Escape(name), LikePattern.EscapeCharacter)</c>
    /// for a case-insensitive equality check.
    /// </summary>
    public static string Escape(string text)
    {
        return text
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter, StringComparison.Ordinal)
            .Replace("%", EscapeCharacter + "%", StringComparison.Ordinal)
            .Replace("_", EscapeCharacter + "_", StringComparison.Ordinal);
    }
}
