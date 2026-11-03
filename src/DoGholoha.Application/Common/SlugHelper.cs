using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DoGholoha.Application.Common;

public static partial class SlugHelper
{
    public static string FromName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return $"product-{Guid.NewGuid():N}"[..16];

        var normalized = name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(c);
            if (uc == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (c is ' ' or '-' or '_' or '‌') sb.Append('-');
        }

        var slug = MultiDash().Replace(sb.ToString().Trim('-'), "-");
        if (string.IsNullOrWhiteSpace(slug) || slug.All(ch => ch == '-'))
            slug = $"p-{Guid.NewGuid():N}"[..12];
        return slug.Length > 180 ? slug[..180].Trim('-') : slug;
    }

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultiDash();
}
