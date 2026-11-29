using System.Text.RegularExpressions;

namespace CarGallery.Host.Errors;

/// <summary>
/// `0029` **D8** · CLARIFY B3 — <c>JsonException.Path</c> → bugünkü alan anahtarı biçimi:
/// <c>$.openingHours.monday[0].start</c> → <c>openingHours.monday.0.start</c>. Yalnız kalıba uyan ve en
/// çok 128 karakterlik yol yazılır; kök (<c>$</c>), kalıp dışı anahtar (<c>['a b']</c>, <c>x-y</c>) ya
/// da uzun yol <c>null</c> döner. Kalıp, bir anahtarın içine konmuş değerin yanıta ve günlüğe taşınmasını
/// engeller (AC-61, AC-62).
/// </summary>
internal static partial class BindingErrorPath
{
    internal const int MaxLength = 128;

    internal static string? From(string? jsonPath)
    {
        if (jsonPath is null || !jsonPath.StartsWith("$.", StringComparison.Ordinal))
        {
            return null;
        }

        string path = IndexPattern().Replace(jsonPath[2..], ".$1");

        return path.Length <= MaxLength && FieldPattern().IsMatch(path) ? path : null;
    }

    [GeneratedRegex(@"\[(\d+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex IndexPattern();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9_]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex FieldPattern();
}
