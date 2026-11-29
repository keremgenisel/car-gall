using System.Collections;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CarGallery.Host.Errors;

/// <summary>
/// `0029` **D8** — <see cref="JsonException.Path"/> → yanıtın <c>field</c>'i (<c>$.specialHours[0].from</c> →
/// <c>specialHours.0.from</c>).
///
/// <para><b>Yol gövdenin TİPİYLE yürünür</b> (QA 2 BULGU-2): bir segment yalnız gövde tipinin bir özelliği ya
/// da bir listenin indeksiyse yazılır. Sözlük (anahtarı istemciden gelir), serbest JSON düğümü ya da tipte
/// karşılığı olmayan bir segmentte yol orada KESİLİR: istemcinin yazdığı anahtar <c>field</c>'e ve günlüğe
/// girmez (<c>openingHours.ISARET7f3a9c</c> → <c>openingHours</c>). Özellik adı istemcinin yazımından değil
/// tipten alınır. Gövde tipi bilinmiyorsa <c>field</c> yoktur.</para>
///
/// <para>Sonuç ayrıca kalıba (<c>^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9_]+)*$</c>) ve 128 karakter sınırına
/// uymalıdır (AC-62).</para>
/// </summary>
internal static partial class BindingErrorPath
{
    internal const int MaxLength = 128;

    internal static string? From(string? jsonPath, Type? bodyType)
    {
        if (bodyType is null || jsonPath is null || !jsonPath.StartsWith('$') || Segments(jsonPath) is not { } segments)
        {
            return null;
        }

        StringBuilder path = new();
        Type current = bodyType;

        foreach ((string text, bool index) in segments)
        {
            if (index)
            {
                if (ElementType(current) is not { } element)
                {
                    break;
                }

                Append(path, text);
                current = element;
                continue;
            }

            if (IsOpen(current) || FindProperty(current, text) is not { } property)
            {
                break;
            }

            Append(path, JsonName(property));
            current = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        }

        string result = path.ToString();
        return result.Length is > 0 and <= MaxLength && FieldPattern().IsMatch(result) ? result : null;
    }

    private static void Append(StringBuilder path, string segment)
    {
        if (path.Length > 0)
        {
            path.Append('.');
        }

        path.Append(segment);
    }

    /// <summary><c>$.a[0].b['c d']</c> → (a), (0, indeks), (b), (c d). Çözülemeyen yol → <c>null</c>.</summary>
    private static List<(string Text, bool Index)>? Segments(string jsonPath)
    {
        List<(string, bool)> segments = [];
        int i = 1;

        while (i < jsonPath.Length)
        {
            if (jsonPath[i] == '.')
            {
                int end = jsonPath.IndexOfAny(['.', '['], i + 1);
                end = end < 0 ? jsonPath.Length : end;
                segments.Add((jsonPath[(i + 1)..end], false));
                i = end;
            }
            else if (jsonPath.AsSpan(i).StartsWith("['", StringComparison.Ordinal))
            {
                int end = jsonPath.IndexOf("']", i + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    return null;
                }

                segments.Add((jsonPath[(i + 2)..end], false));
                i = end + 2;
            }
            else if (jsonPath[i] == '[')
            {
                int end = jsonPath.IndexOf(']', i + 1);
                if (end <= i + 1 || jsonPath.AsSpan(i + 1, end - i - 1).ContainsAnyExceptInRange('0', '9'))
                {
                    return null;
                }

                segments.Add((jsonPath[(i + 1)..end], true));
                i = end + 1;
            }
            else
            {
                return null;
            }
        }

        return segments;
    }

    /// <summary>Anahtarı istemciden gelen ya da şekli tipte olmayan değer: sözlük ve serbest JSON.</summary>
    private static bool IsOpen(Type type) =>
        type == typeof(object)
        || typeof(JsonNode).IsAssignableFrom(type)
        || type == typeof(JsonElement)
        || type == typeof(JsonDocument)
        || typeof(IDictionary).IsAssignableFrom(type)
        || Implements(type, typeof(IDictionary<,>))
        || Implements(type, typeof(IReadOnlyDictionary<,>));

    private static Type? ElementType(Type type)
    {
        if (type.IsArray)
        {
            return type.GetElementType();
        }

        if (type == typeof(string) || IsOpen(type))
        {
            return null;
        }

        Type? enumerable = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? type
            : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        Type? element = enumerable?.GetGenericArguments()[0];
        return element is null ? null : Nullable.GetUnderlyingType(element) ?? element;
    }

    private static bool Implements(Type type, Type generic) =>
        (type.IsGenericType && type.GetGenericTypeDefinition() == generic)
        || type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == generic);

    /// <summary>Web varsayılanı: büyük/küçük harf duyarsız; <see cref="JsonPropertyNameAttribute"/> önce.</summary>
    private static PropertyInfo? FindProperty(Type type, string segment) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(property => property.GetIndexParameters().Length == 0
                && string.Equals(JsonName(property), segment, StringComparison.OrdinalIgnoreCase));

    private static string JsonName(PropertyInfo property) =>
        property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name);

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9_]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex FieldPattern();
}
