using System.Globalization;
using System.Text.RegularExpressions;

namespace SmartTextExpander.Core.Matching;

/// <summary>
/// Dynamic variables inside snippet text: {date} {time} {day} {month} {year} are filled automatically;
/// every other {name} (e.g. {customer_name}, {order_number} or any custom name) is asked from the user.
/// </summary>
public static class VariableProcessor
{
    private static readonly Regex Token = new(@"\{([A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.Compiled);
    public static readonly string[] BuiltIn = { "date", "time", "day", "month", "year" };

    public static bool IsBuiltIn(string name) => BuiltIn.Contains(name, StringComparer.OrdinalIgnoreCase);
    public static bool IsValidName(string name) => Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$");

    public static IReadOnlyList<string> GetPromptVariables(string text)
    {
        var seen = new List<string>();
        foreach (Match m in Token.Matches(text))
        {
            var n = m.Groups[1].Value;
            if (!IsBuiltIn(n) && !seen.Contains(n, StringComparer.OrdinalIgnoreCase)) seen.Add(n);
        }
        return seen;
    }

    public static string DisplayName(string name) => name.ToLowerInvariant() switch
    {
        "customer_name" => "اسم العميل",
        "order_number" => "رقم الطلب",
        _ => name.Replace('_', ' ')
    };

    private static CultureInfo Arabic()
    {
        try { return CultureInfo.GetCultureInfo("ar-IQ"); } catch { return CultureInfo.InvariantCulture; }
    }

    public static string Resolve(string text, IDictionary<string, string>? values, DateTime? now = null)
    {
        var t = now ?? DateTime.Now;
        var ar = Arabic();
        var inv = CultureInfo.InvariantCulture;
        return Token.Replace(text, m =>
        {
            var n = m.Groups[1].Value;
            switch (n.ToLowerInvariant())
            {
                case "date": return t.ToString("yyyy/MM/dd", inv);
                case "time": return t.ToString("HH:mm", inv);
                case "day": return t.ToString("dddd", ar);
                case "month": return t.ToString("MMMM", ar);
                case "year": return t.Year.ToString(inv);
            }
            if (values != null)
                foreach (var kv in values)
                    if (string.Equals(kv.Key, n, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            return m.Value; // unknown & unanswered: leave the token untouched
        });
    }
}
