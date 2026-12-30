using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using KhoHstl.DuLieu;

namespace KhoHstl.GiaoDien;

/// <summary>Chữ HTML đã an toàn, không thoát lại khi in ra.</summary>
public sealed record AnToan(string Html)
{
    public override string ToString() => Html;
}

/// <summary>Dữ liệu đưa vào mẫu: tên → giá trị.</summary>
public class Tui : Dictionary<string, object?>
{
    public Tui() { }
    public Tui(IDictionary<string, object?> goc) : base(goc) { }
}

/// <summary>Đọc và so sánh giá trị theo đúng quy tắc của mẫu bản cũ (đúng/sai, None, tên trường kiểu hs.don_vi.ten).</summary>
public static class GiaTri
{
    private static readonly ConcurrentDictionary<(Type, string), Func<object, object?>?> BoNho = new();

    /// <summary>Lấy thuộc tính theo tên; thấy = false khi không có.</summary>
    public static object? Lay(object? o, string ten, out bool thay)
    {
        thay = true;
        switch (o)
        {
            case null: thay = false; return null;
            case NhatKyHeThong nk when ten is "du_lieu_truoc" or "du_lieu_sau":
                return ChuanHoaJson.Doc(ten == "du_lieu_sau" ? nk.DuLieuSau : nk.DuLieuTruoc);
            case string s when ten == "splitlines": return s.Length == 0 ? [] : s.TrimEnd('\n').Split('\n');
            case Bieu b when b.Tim(ten) is { } o1: return o1;
            case IDictionary<string, object?> d:
                if (d.TryGetValue(ten, out var v)) return v is Delegate f ? f.DynamicInvoke() : v;
                if (ten == "items") return d.Select(x => (object?)(x.Key, x.Value)).ToList();
                break;
            case ITuple t when int.TryParse(ten, NumberStyles.None, CultureInfo.InvariantCulture, out var i):
                if (i < t.Length) return t[i];
                thay = false;
                return null;
            case IList l when int.TryParse(ten, NumberStyles.None, CultureInfo.InvariantCulture, out var i):
                if (i < l.Count) return l[i];
                thay = false;
                return null;
            case IDictionary d2:
                foreach (DictionaryEntry e in d2) if (Chu(e.Key) == ten) return e.Value;
                if (ten == "items") return d2.Cast<DictionaryEntry>().Select(x => (object?)(x.Key, x.Value)).ToList();
                break;
        }
        var doc = BoNho.GetOrAdd((o.GetType(), ten), static k => Tim(k.Item1, k.Item2));
        if (doc is not null) return doc(o);
        if (ten == "count" && o is IEnumerable ds) return DoDai(ds);
        if (ten is "all" && o is IEnumerable) return o;
        thay = false;
        return null;
    }

    private static Func<object, object?>? Tim(Type t, string ten)
    {
        var cs = TenGoi.SangCSharp(ten);
        IEnumerable<string> cacTen = ten == "pk" ? ["Pk", "Id"] : ten.StartsWith("get_") && ten.EndsWith("_display")
            ? [TenGoi.SangCSharp(ten[4..^8]) + "HienThi"] : [cs, ten, "Ds" + cs];
        const BindingFlags co = BindingFlags.Public | BindingFlags.Instance;
        foreach (var n in cacTen)
        {
            if (t.GetProperties(co).FirstOrDefault(p => p.Name == n && p.GetIndexParameters().Length == 0) is { } p) return p.GetValue;
            if (t.GetMethods(co).FirstOrDefault(m => m.Name == n && m.GetParameters().Length == 0 && m.ReturnType != typeof(void)) is { } m)
                return o => m.Invoke(o, null);
            if (t.GetField(n, co) is { } f) return f.GetValue;
        }
        return null;
    }

    public static bool Dung(object? v) => v switch
    {
        null => false,
        bool b => b,
        string s => s.Length > 0,
        AnToan a => a.Html.Length > 0,
        int i => i != 0,
        long i => i != 0,
        double d => d != 0,
        decimal d => d != 0,
        ICollection c => c.Count > 0,
        IEnumerable e => e.Cast<object?>().Any(),
        _ => true,
    };

    public static int DoDai(object? v) => v switch
    {
        null => 0,
        string s => new StringInfo2(s).Length,
        AnToan a => new StringInfo2(a.Html).Length,
        ICollection c => c.Count,
        ITuple t => t.Length,
        IEnumerable e => e.Cast<object?>().Count(),
        _ => 0,
    };

    /// <summary>Độ dài theo ký tự (code point) như Python.</summary>
    private readonly struct StringInfo2(string s)
    {
        public int Length => s.Length - s.Count(char.IsLowSurrogate);
    }

    public static bool Bang(object? a, object? b)
    {
        if (a is null || b is null) return a is null && b is null;
        if (LaSo(a, out var x) && LaSo(b, out var y)) return x == y;
        if (a is AnToan) a = a.ToString();
        if (b is AnToan) b = b.ToString();
        if (a is IThucThe && b is IThucThe && !ReferenceEquals(a, b))
            return Lay(a, "pk", out var ta) is { } ia && ta && Lay(b, "pk", out _) is { } ib && LoaiThat(a) == LoaiThat(b) && ia.Equals(ib);
        return a!.Equals(b);
    }

    private static Type LoaiThat(object o) => o.GetType() is { Namespace: "Castle.Proxies" } t ? t.BaseType! : o.GetType();

    private static bool LaSo(object v, out decimal d)
    {
        switch (v)
        {
            case int or long or short or decimal or byte: d = Convert.ToDecimal(v, CultureInfo.InvariantCulture); return true;
            case double f: d = (decimal)f; return true;
            case bool b: d = b ? 1 : 0; return true;
            default: d = 0; return false;
        }
    }

    /// <summary>So lớn bé; kiểu không so được thì trả về null (điều kiện coi như sai).</summary>
    public static int? So(object? a, object? b)
    {
        if (a is null || b is null) return null;
        if (LaSo(a, out var x) && LaSo(b, out var y)) return x.CompareTo(y);
        if (a.GetType() == b.GetType() && a is IComparable c && a is not string) return c.CompareTo(b);
        return a is string s && b is string t ? string.CompareOrdinal(s, t) : null;
    }

    public static bool Trong(object? a, object? ds) => ds switch
    {
        null => false,
        string s => a is not null && s.Contains(Chu(a), StringComparison.Ordinal),
        AnToan s => a is not null && s.Html.Contains(Chu(a), StringComparison.Ordinal),
        ISet<string> h => a is not null && h.Contains(Chu(a)),
        IDictionary<string, object?> d => a is not null && d.ContainsKey(Chu(a)),
        IDictionary d => d.Keys.Cast<object?>().Any(k => Bang(a, k)),
        IEnumerable e => e.Cast<object?>().Any(x => Bang(a, x)),
        ITuple t => Enumerable.Range(0, t.Length).Any(i => Bang(a, t[i])),
        _ => false,
    };

    /// <summary>Đổi ra chữ như bản cũ: ngày giờ theo cách viết tiếng Việt, số thập phân dùng dấu phẩy.</summary>
    public static string Chu(object? v) => v switch
    {
        null => "None",
        string s => s,
        bool b => b ? "True" : "False",
        DateTime d => DinhDangNgay.Ghi(d, "H:i \\N\\g\\à\\y d \\t\\h\\á\\n\\g n \\n\\ă\\m Y"),
        DateOnly d => DinhDangNgay.Ghi(d, "\\N\\g\\à\\y d \\t\\h\\á\\n\\g n \\n\\ă\\m Y"),
        TimeOnly d => DinhDangNgay.Ghi(d, "H:i"),
        double or decimal => Convert.ToString(v, CultureInfo.InvariantCulture)!.Replace('.', ','),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        ITuple t => "(" + string.Join(", ", Enumerable.Range(0, t.Length).Select(i => Repr(t[i]))) + ")",
        IDictionary<string, object?> d => "{" + string.Join(", ", d.Select(x => $"'{x.Key}': {Repr(x.Value)}")) + "}",
        IList l => "[" + string.Join(", ", l.Cast<object?>().Select(Repr)) + "]",
        _ => v.ToString() ?? "",
    };

    private static string Repr(object? v) => v is string s ? $"'{s}'" : Chu(v);

    public static string Thoat(string s)
    {
        if (s.AsSpan().IndexOfAny("&<>\"'") < 0) return s;
        var ra = new StringBuilder(s.Length + 16);
        foreach (var c in s)
        {
            switch (c)
            {
                case '&': ra.Append("&amp;"); break;
                case '<': ra.Append("&lt;"); break;
                case '>': ra.Append("&gt;"); break;
                case '"': ra.Append("&quot;"); break;
                case '\'': ra.Append("&#x27;"); break;
                default: ra.Append(c); break;
            }
        }
        return ra.ToString();
    }

    public static string Html(object? v) => v switch { AnToan a => a.Html, ICoHtml o => o.Html, _ => Thoat(Chu(v)) };

    public static IEnumerable<object?> DuyetQua(object? v) => v switch
    {
        null => [],
        AnToan a => DuyetQua(a.Html),
        string s => s.EnumerateRunes().Select(r => (object?)r.ToString()),
        IDictionary<string, object?> d => d.Keys,
        OChon o => o.CacO(),
        IEnumerable e => e.Cast<object?>(),
        ITuple t => Enumerable.Range(0, t.Length).Select(i => t[i]),
        _ => throw new InvalidOperationException($"Không duyệt qua được giá trị kiểu {v.GetType().Name}"),
    };
}

/// <summary>Định dạng ngày giờ theo ký hiệu của mẫu bản cũ (d/m/Y H:i).</summary>
public static class DinhDangNgay
{
    private static readonly string[] Thu = ["Chủ nhật", "Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7"];

    public static string Ghi(object v, string mau)
    {
        var d = v switch
        {
            DateTime t => Gio.DiaPhuong(t),
            DateOnly t => t.ToDateTime(TimeOnly.MinValue),
            TimeOnly t => DateOnly.MinValue.ToDateTime(t),
            _ => throw new ArgumentException($"Không phải ngày giờ: {v.GetType().Name}"),
        };
        var ra = new StringBuilder();
        for (var i = 0; i < mau.Length; i++)
        {
            var c = mau[i];
            if (c == '\\' && i + 1 < mau.Length) { ra.Append(mau[++i]); continue; }
            ra.Append(c switch
            {
                'd' => d.Day.ToString("00"), 'j' => d.Day.ToString(), 'm' => d.Month.ToString("00"), 'n' => d.Month.ToString(),
                'Y' => d.Year.ToString("0000"), 'y' => (d.Year % 100).ToString("00"), 'H' => d.Hour.ToString("00"),
                'G' => d.Hour.ToString(), 'i' => d.Minute.ToString("00"), 's' => d.Second.ToString("00"),
                'l' => Thu[(int)d.DayOfWeek],
                _ => char.IsAsciiLetter(c) ? throw new NotSupportedException($"Ký hiệu ngày giờ chưa hỗ trợ: {c}") : c.ToString(),
            });
        }
        return ra.ToString();
    }
}
