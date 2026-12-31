using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace KhoHstl.In;

/// <summary>Một thẻ hoặc một đoạn chữ của mẫu in (HTML do chính phần mềm dựng, nên chỉ đọc phần cú pháp các mẫu in dùng).</summary>
internal sealed partial class Nut
{
    public string Ten { get; init; } = "";
    public string Chu { get; init; } = "";
    public Nut? Cha { get; init; }
    public List<Nut> Con { get; } = [];
    public Dictionary<string, string> ThuocTinh { get; init; } = [];
    public string[] Lop => _lop ??= ThuocTinh.GetValueOrDefault("class", "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
    private string[]? _lop;

    public bool LaChu => Ten == "";
    public bool Co(string lop) => Lop.Contains(lop);
    public bool TrongLop(string lop) { for (var n = Cha; n is not null; n = n.Cha) if (n.Co(lop)) return true; return false; }
    public IEnumerable<Nut> The => Con.Where(c => !c.LaChu);
    public IEnumerable<Nut> Tim(Func<Nut, bool> f) => Con.SelectMany(c => (f(c) ? [c] : Enumerable.Empty<Nut>()).Concat(c.Tim(f)));
    public string ToanChu => LaChu ? Chu : string.Concat(Con.Select(c => c.Ten == "br" ? "\n" : c.ToanChu));
    public int So(string ten) => int.TryParse(ThuocTinh.GetValueOrDefault(ten), out var n) ? n : 1;

    /// <summary>Giá trị trong style="..." viết ngay ở thẻ.</summary>
    public string? Kieu(string ten) => ThuocTinh.TryGetValue("style", out var s)
        ? s.Split(';').Select(x => x.Split(':', 2)).Where(x => x.Length == 2 && x[0].Trim() == ten).Select(x => x[1].Trim()).FirstOrDefault() : null;

    /// <summary>Độ dài mm hoặc pt trong style, đổi ra pt.</summary>
    public double? KieuPt(string ten) => Kieu(ten) is not { } v ? null : v.EndsWith("mm") && double.TryParse(v[..^2], CultureInfo.InvariantCulture, out var mm) ? mm / 25.4 * 72
        : v.EndsWith("pt") && double.TryParse(v[..^2], CultureInfo.InvariantCulture, out var pt) ? pt : null;

    [GeneratedRegex(@"<!--.*?-->|<!doctype[^>]*>|<(?<dong>/?)(?<ten>[a-zA-Z][a-zA-Z0-9]*)(?<tt>(?:[^>""']|""[^""]*""|'[^']*')*)>", RegexOptions.Singleline | RegexOptions.IgnoreCase)] private static partial Regex MauThe();
    [GeneratedRegex(@"([^\s=/>""']+)(?:\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>""']+)))?")] private static partial Regex MauThuocTinh();
    private static readonly HashSet<string> KhongDong = ["br", "meta", "link", "input", "img", "hr", "path"];

    public static Nut Doc(string html)
    {
        var goc = new Nut { Ten = "goc" };
        var o = goc;
        var vt = 0;
        void ThemChu(int den) { if (den > vt && o.Ten is not ("style" or "script" or "title" or "svg")) o.Con.Add(new() { Chu = WebUtility.HtmlDecode(html[vt..den]), Cha = o }); }
        foreach (Match m in MauThe().Matches(html))
        {
            ThemChu(m.Index);
            vt = m.Index + m.Length;
            var ten = m.Groups["ten"].Value.ToLowerInvariant();
            if (ten == "") continue;
            if (m.Groups["dong"].Length > 0)
            {
                var n = o;
                while (n is not null && n.Ten != ten) n = n.Cha;
                if (n?.Cha is { } cha) o = cha;
                continue;
            }
            var moi = new Nut { Ten = ten, Cha = o, ThuocTinh = MauThuocTinh().Matches(m.Groups["tt"].Value).GroupBy(x => x.Groups[1].Value.ToLowerInvariant()).ToDictionary(g => g.Key, g => WebUtility.HtmlDecode(g.First().Groups[2].Value + g.First().Groups[3].Value + g.First().Groups[4].Value)) };
            o.Con.Add(moi);
            if (!KhongDong.Contains(ten)) o = moi;
        }
        ThemChu(html.Length);
        return goc;
    }
}
