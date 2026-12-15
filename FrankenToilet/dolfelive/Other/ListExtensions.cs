using System.Collections.Generic;
using System.Linq;

namespace FrankenToilet.dolfelive;

public static class ListExtensions
{
    public static string ToJoinedString<T>(this List<T> list)
    {
        return string.Join(separator: ", ", values: list.Select(selector: _ => _?.ToString()));
    }
}