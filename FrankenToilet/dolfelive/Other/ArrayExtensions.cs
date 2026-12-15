using System.Linq;

namespace FrankenToilet.dolfelive;

public static class ArrayExtensions
{
    public static string ToJoinedString<T>(this T[] array)
    {
        return string.Join(separator: ", ", values: array.Select(selector: i => i?.ToString()));
    }
}