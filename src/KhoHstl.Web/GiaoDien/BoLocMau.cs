using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KhoHstl.GiaoDien;

/// <summary>Các bộ lọc dùng trong mẫu, cùng kết quả với bản cũ.</summary>
public static class BoLocMau
{
    public static Dictionary<string, Func<object?, object?, object?>> MacDinh() => new()
    {
        ["default"] = (v, t) => GiaTri.Dung(v) ? v : t,
        ["date"] = Ngay,
        ["time"] = Ngay,
        ["length"] = (v, _) => GiaTri.DoDai(v),
        ["upper"] = (v, _) => GiuAnToan(v, GiaTri.Chu(v).ToUpperInvariant(), false),
        ["lower"] = (v, _) => GiuAnToan(v, GiaTri.Chu(v).ToLowerInvariant(), true),
        ["truncatechars"] = (v, t) => CatNgan(GiaTri.Chu(v), (int)So(t)),
        ["linebreaksbr"] = (v, _) => new AnToan(Regex.Replace(GiaTri.Html(v), "\r\n|\r|\n", "<br>")),
        ["slice"] = Cat,
        ["join"] = (v, t) => new AnToan(string.Join(GiaTri.Html(t), GiaTri.DuyetQua(v).Select(GiaTri.Html))),
        ["add"] = (v, t) => So(v) + So(t),
        ["stringformat"] = (v, t) => GiaTri.Chu(t) is "s" ? GiaTri.Chu(v) : GiaTri.Chu(t) is "d" ? (v is null or "" ? "" : GiaTri.Chu(v)) : throw new NotSupportedException($"stringformat:{t}"),
        ["urlencode"] = (v, t) => MaHoa(GiaTri.Chu(v), t is null ? "/" : GiaTri.Chu(t)),
        ["unlocalize"] = (v, _) => v is double d ? d.ToString("0.0###############", CultureInfo.InvariantCulture) : GiaTri.Chu(v),
        ["make_list"] = (v, _) => GiaTri.DuyetQua(GiaTri.Chu(v)).ToList(),
        ["escapejs"] = (v, _) => new AnToan(ThoatJs(GiaTri.Chu(v))),
        ["json_script"] = (v, t) => new AnToan(JsonTrongTrang(v, t is null ? null : GiaTri.Chu(t))),
    };

    private static object GiuAnToan(object? v, string s, bool giu) => v is AnToan && giu ? new AnToan(s) : s;

    private static object? Ngay(object? v, object? mau) => v is null or "" ? "" : DinhDangNgay.Ghi(v, GiaTri.Chu(mau));

    private static long So(object? v) => v switch
    {
        int or long or short => Convert.ToInt64(v),
        _ => long.Parse(GiaTri.Chu(v), CultureInfo.InvariantCulture),
    };

    /// <summary>Cắt còn n ký tự kể cả dấu "…" ở cuối.</summary>
    public static string CatNgan(string s, int n)
    {
        s = s.Normalize(NormalizationForm.FormC);
        var ds = s.EnumerateRunes().ToList();
        if (ds.Count <= n) return s;
        // Dấu kết hợp không tính vào độ dài.
        var ra = new StringBuilder();
        var dem = 0;
        foreach (var r in ds)
        {
            if (Rune.GetUnicodeCategory(r) != UnicodeCategory.NonSpacingMark && ++dem > n) break;
            ra.Append(r.ToString());
        }
        if (ra.Length == s.Length) return s;
        ra.Clear();
        dem = 0;
        foreach (var r in ds)
        {
            if (Rune.GetUnicodeCategory(r) != UnicodeCategory.NonSpacingMark && ++dem > n - 1) break;
            ra.Append(r.ToString());
        }
        return ra + "…";
    }

    private static object? Cat(object? v, object? t)
    {
        var p = GiaTri.Chu(t).Split(':');
        int? Doc(int i) => p.Length > i && p[i] != "" ? int.Parse(p[i], CultureInfo.InvariantCulture) : null;
        var (bd, kt) = p.Length == 1 ? (null, Doc(0)) : (Doc(0), Doc(1));
        var ds = GiaTri.DuyetQua(v is AnToan a ? a.Html : v).ToList();
        int Chuan(int x) => Math.Clamp(x < 0 ? ds.Count + x : x, 0, ds.Count);
        var (i, j) = (Chuan(bd ?? 0), Chuan(kt ?? ds.Count));
        var kq = i < j ? ds.GetRange(i, j - i) : [];
        return v is string or AnToan ? string.Concat(kq) : kq;
    }

    /// <summary>Như urllib.parse.quote: giữ chữ, số, _.-~ và các ký tự trong giu.</summary>
    public static string MaHoa(string s, string giu = "")
    {
        var ra = new StringBuilder();
        foreach (var b in Encoding.UTF8.GetBytes(s))
        {
            var c = (char)b;
            if (b < 128 && (char.IsAsciiLetterOrDigit(c) || "_.-~".Contains(c) || giu.Contains(c))) ra.Append(c);
            else ra.Append('%').Append(b.ToString("X2"));
        }
        return ra.ToString();
    }

    /// <summary>Như urllib.parse.urlencode: khoảng trắng thành dấu +.</summary>
    public static string ThamSo(IEnumerable<(string, object?)> ds) =>
        string.Join('&', ds.Select(x => MaHoa(x.Item1, " ").Replace(' ', '+') + "=" + MaHoa(GiaTri.Chu(x.Item2), " ").Replace(' ', '+')));

    private static string ThoatJs(string s)
    {
        var ra = new StringBuilder();
        foreach (var c in s)
        {
            if (c < 32 || "\\'\"><&=-;`".Contains(c) || c is '\u2028' or '\u2029') ra.Append("\\u").Append(((int)c).ToString("X4"));
            else ra.Append(c);
        }
        return ra.ToString();
    }

    public static string JsonTrongTrang(object? v, string? id)
    {
        var j = ChuanHoaJson.GhiThuong(v);
        j = j.Replace("<", "\\u003C").Replace(">", "\\u003E").Replace("&", "\\u0026");
        return id is null ? $"<script type=\"application/json\">{j}</script>" : $"<script id=\"{GiaTri.Thoat(id)}\" type=\"application/json\">{j}</script>";
    }
}

/// <summary>Chuỗi đã là JSON (đọc từ cột JSON của CSDL), đưa vào trang không mã hóa lại.</summary>
public sealed record ChuoiJson(string Json);
