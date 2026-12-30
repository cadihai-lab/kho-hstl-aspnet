using System.Globalization;
using System.Text;
using System.Text.Json;

namespace KhoHstl.NenTang;

/// <summary>
/// JSON chuẩn hóa trùng từng byte với json.dumps(sort_keys=True, ensure_ascii=False, separators=(",", ":")) của bản cũ.
/// Mã băm của nhật ký tính trên chuỗi này nên không được đổi cách ghi.
/// </summary>
public static class ChuanHoaJson
{
    public static string Ghi(object? v)
    {
        var s = new StringBuilder();
        Ghi(s, v, true);
        return s.ToString();
    }

    /// <summary>Như json.dumps mặc định: giữ thứ tự khóa, có dấu cách sau dấu phẩy và hai chấm, chữ có dấu ghi dạng \\uXXXX.</summary>
    public static string GhiThuong(object? v)
    {
        var s = new StringBuilder();
        Ghi(s, v, false);
        return s.ToString();
    }

    public static object? Doc(string? json)
    {
        if (json is null) return null;
        using var d = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 256 });
        return Doc(d.RootElement);
    }

    private static object? Doc(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Object => e.EnumerateObject().GroupBy(p => p.Name).ToDictionary(g => g.Key, g => Doc(g.Last().Value)),
        JsonValueKind.Array => e.EnumerateArray().Select(Doc).ToList(),
        JsonValueKind.String => e.GetString(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number => e.TryGetInt64(out var n) && !e.GetRawText().AsSpan().ContainsAny('.', 'e', 'E') ? (object)n : e.GetDouble(),
        _ => null,
    };

    private static void Ghi(StringBuilder s, object? v, bool chuan)
    {
        switch (v)
        {
            case null: s.Append("null"); break;
            case bool b: s.Append(b ? "true" : "false"); break;
            case string t: Chuoi(s, t, chuan); break;
            case int or long or short: s.Append(Convert.ToInt64(v).ToString(CultureInfo.InvariantCulture)); break;
            case double d: s.Append(SoThuc(d)); break;
            case DateTime d: Chuoi(s, IsoPython(d, ' '), chuan); break;
            case DateOnly d: Chuoi(s, d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), chuan); break;
            case TimeOnly d: Chuoi(s, d.ToString(d.Ticks % TimeSpan.TicksPerSecond == 0 ? "HH:mm:ss" : "HH:mm:ss.ffffff", CultureInfo.InvariantCulture), chuan); break;
            case Guid g: Chuoi(s, g.ToString(), chuan); break;
            case IDictionary<string, object?> m:
                s.Append('{');
                var dau = true;
                foreach (var k in chuan ? m.Keys.Order(ThuTuPython.Chung) : m.Keys.AsEnumerable())
                {
                    if (!dau) s.Append(chuan ? "," : ", ");
                    dau = false;
                    Chuoi(s, k, chuan);
                    s.Append(chuan ? ":" : ": ");
                    Ghi(s, m[k], chuan);
                }
                s.Append('}');
                break;
            case GiaoDien.ChuoiJson j: Ghi(s, Doc(j.Json), chuan); break;
            case System.Runtime.CompilerServices.ITuple t:
                Ghi(s, Enumerable.Range(0, t.Length).Select(i => t[i]).ToList(), chuan);
                break;
            case System.Collections.IEnumerable ds:
                s.Append('[');
                var dau2 = true;
                foreach (var x in ds)
                {
                    if (!dau2) s.Append(chuan ? "," : ", ");
                    dau2 = false;
                    Ghi(s, x, chuan);
                }
                s.Append(']');
                break;
            default: Chuoi(s, v.ToString() ?? "", chuan); break;
        }
    }

    /// <summary>Như datetime.isoformat() (hoặc str() khi ngan=' '): bỏ phần micro giây khi bằng 0.</summary>
    public static string IsoPython(DateTime utc, char ngan = 'T')
    {
        var micro = utc.Ticks % TimeSpan.TicksPerSecond / 10;
        var s = utc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ngan + utc.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        return s + (micro == 0 ? "" : "." + micro.ToString("000000", CultureInfo.InvariantCulture)) + "+00:00";
    }

    private static string SoThuc(double d)
    {
        if (d == Math.Floor(d) && Math.Abs(d) < 1e16) return d.ToString("0", CultureInfo.InvariantCulture) + ".0";
        var r = d.ToString("R", CultureInfo.InvariantCulture);
        if (!r.Contains('E')) return r;
        // Python: 1e-05, 1.5e+16; .NET: 1E-05, 1.5E+16
        return r.Replace('E', 'e');
    }

    private static void Chuoi(StringBuilder s, string t, bool chuan)
    {
        s.Append('"');
        foreach (var c in t)
        {
            switch (c)
            {
                case '"': s.Append("\\\""); break;
                case '\\': s.Append("\\\\"); break;
                case '\n': s.Append("\\n"); break;
                case '\r': s.Append("\\r"); break;
                case '\t': s.Append("\\t"); break;
                case '\b': s.Append("\\b"); break;
                case '\f': s.Append("\\f"); break;
                default:
                    if (c < 0x20 || !chuan && c > 0x7e) s.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else s.Append(c);
                    break;
            }
        }
        s.Append('"');
    }
}

/// <summary>So chuỗi theo mã ký tự (code point) như Python, không theo mã UTF-16.</summary>
public sealed class ThuTuPython : IComparer<string>
{
    public static readonly ThuTuPython Chung = new();

    public int Compare(string? a, string? b)
    {
        if (a is null || b is null) return Comparer<object>.Default.Compare(a, b);
        for (int i = 0, n = Math.Min(a.Length, b.Length); i < n; i++)
        {
            if (a[i] == b[i]) continue;
            bool ta = char.IsSurrogate(a[i]), tb = char.IsSurrogate(b[i]);
            return ta == tb ? a[i].CompareTo(b[i]) : ta ? 1 : -1;
        }
        return a.Length.CompareTo(b.Length);
    }
}
