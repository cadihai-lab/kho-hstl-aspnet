using System.Text.Json;
using System.Text.RegularExpressions;

namespace KhoHstl.GiaoDien;

/// <summary>Đường dẫn các trang theo tên. Bảng tên giữ như bản cũ (duong_dan.json).</summary>
public static partial class DuongDan
{
    public static readonly Dictionary<string, string> Bang = DocBang();

    private static Dictionary<string, string> DocBang()
    {
        using var s = typeof(DuongDan).Assembly.GetManifestResourceStream("KhoHstl.duong_dan.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(s)!;
    }

    public static string Tao(string ten, params object?[] ts)
    {
        if (!Bang.TryGetValue(ten, out var mau)) throw new InvalidOperationException($"Không có trang tên {ten}");
        var i = 0;
        var kq = Bien().Replace(mau, _ => i < ts.Length && ts[i] is not (null or "")
            ? BoLocMau.MaHoa(GiaTri.Chu(ts[i++]), "/~:@!$&'()*+,;=")
            : throw new InvalidOperationException($"Trang {ten} thiếu tham số thứ {i + 1}"));
        return i == ts.Length ? kq : throw new InvalidOperationException($"Trang {ten} thừa tham số");
    }

    /// <summary>Mẫu đường dẫn theo cú pháp ASP.NET: /ho-so/&lt;int:pk&gt;/ → /ho-so/{pk:long}/.</summary>
    public static string MauRoute(string ten) => Bien().Replace(Bang[ten], m => m.Groups[1].Value switch
    {
        "int" => $"{{{m.Groups[2].Value}:long}}",
        "uuid" => $"{{{m.Groups[2].Value}:guid}}",
        "slug" => $"{{{m.Groups[2].Value}:regex(^[[-a-zA-Z0-9_]]+$)}}",
        _ => $"{{{m.Groups[2].Value}}}",
    });

    [GeneratedRegex("<(int|str|slug|uuid):([a-z_]+)>")]
    private static partial Regex Bien();

    private static readonly Lazy<List<(string Ten, Regex Mau)>> MauKhop = new(() => [.. Bang.Select(x => (x.Key, new Regex("^" + string.Concat(Regex.Split(x.Value, "(<[a-z]+:[a-z_]+>)").Select(p =>
        p.StartsWith("<int") ? "[0-9]+" : p.StartsWith("<slug") ? "[-a-zA-Z0-9_]+" : p.StartsWith('<') ? "[^/]+" : Regex.Escape(p))) + "$")))]);

    /// <summary>Tên trang của một địa chỉ; null nếu không có trang nào.</summary>
    public static string? TimTen(string duongDan) => MauKhop.Value.Find(m => m.Mau.IsMatch(duongDan)).Ten;

    /// <summary>Địa chỉ gần nhất phía trên có trong ứng dụng: /xet-huy/1/tep/ → /xet-huy/1/.</summary>
    public static string TrangCha(string duongDan)
    {
        var phan = duongDan.Trim('/').Split('/').SkipLast(1).ToList();
        for (; phan.Count > 0; phan.RemoveAt(phan.Count - 1))
        {
            var url = "/" + string.Join('/', phan) + "/";
            if (TimTen(url) is not null) return url;
        }
        return "/";
    }
}
