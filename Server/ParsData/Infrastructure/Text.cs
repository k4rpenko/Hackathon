using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ParsData.Infrastructure;

public static partial class Text
{
    /// <summary>"Košice" -> "kosice", для нечіткого порівняння назв.</summary>
    public static string Fold(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var n = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(n.Length);
        foreach (var c in n)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant().Trim();
    }

    public static string Collapse(string? s) =>
        string.IsNullOrEmpty(s) ? "" : Ws().Replace(s.Replace('\u00A0', ' '), " ").Trim();

    public static string FlightNo(string s) => Ws().Replace(s.ToUpperInvariant(), "");

    [GeneratedRegex(@"\s+")]
    private static partial Regex Ws();
}
