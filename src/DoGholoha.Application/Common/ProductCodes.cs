namespace DoGholoha.Application.Common;

public static class ProductCodes
{
    public static string Format(int number) => number.ToString("0000");

    /// <summary>Product codes are digits only. A leading DG prefix is removed.</summary>
    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "";
        var value = Compact(code.Trim()).ToUpperInvariant();
        if (value.StartsWith("DG", StringComparison.Ordinal))
            value = value[2..];
        return value;
    }

    public static string Next(IEnumerable<string?> existing)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var code in existing)
        {
            var bare = Normalize(code);
            if (bare.Length > 0) used.Add(bare);
        }
        var n = 1001;
        while (used.Contains(Format(n))) n++;
        return Format(n);
    }

    public static bool Matches(string? code, string search)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(search)) return false;
        if (code.Contains(search, StringComparison.OrdinalIgnoreCase)) return true;
        var compactCode = Normalize(code);
        var compactSearch = Normalize(search);
        return compactSearch.Length > 0 && compactCode.Contains(compactSearch, StringComparison.OrdinalIgnoreCase);
    }

    private static string Compact(string value) =>
        value.Replace(" ", "", StringComparison.Ordinal)
            .Replace("-", "", StringComparison.Ordinal)
            .Replace("ـ", "", StringComparison.Ordinal);
}
