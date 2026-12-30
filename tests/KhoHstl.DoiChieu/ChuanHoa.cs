using System.Text;
using System.Text.RegularExpressions;

namespace KhoHstl.DoiChieu;

/// <summary>Đưa HTML của hai bản về cùng một cách viết để so: bỏ khoảng trắng thừa, sắp thuộc tính, bỏ mã thay đổi mỗi lần.</summary>
public static partial class ChuanHoa
{
    [GeneratedRegex(@"<!--.*?-->|<[^>""']*(?:(?:""[^""]*""|'[^']*')[^>""']*)*>", RegexOptions.Singleline)] private static partial Regex The();
    [GeneratedRegex(@"([^\s=/>""']+)(?:\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+))?", RegexOptions.Singleline)] private static partial Regex Tt();
    [GeneratedRegex(@"\s+")] private static partial Regex Trang();

    public static List<string> Html(string s)
    {
        s = Regex.Replace(s, @"<input type=""hidden"" name=""initial-[^>]*>", "");
        s = Regex.Replace(s, @"(name=""csrfmiddlewaretoken"" value=""|name=""csrf-token"" content=""|data-csrf="")[^""]*", "$1X");
        s = Regex.Replace(s, @"(/static/[^""'?\s]+?)(\.[0-9a-f]{12})?(\.[a-z0-9]+)(\?v=[0-9a-f]+)?(?=[""'\s])", "$1$3");
        // Phần bản mới có thêm so với bản cũ (tải Word, in gáy).
        s = Regex.Replace(s, @"<!--moi-->.*?<!--/moi-->| data-ma=""[^""]*""", "", RegexOptions.Singleline);
        s = Regex.Replace(s, @" aria-invalid=""true""| aria-describedby=""[^""]*""", "");
        var ra = new List<string>();
        var vt = 0;
        void Chu(string t)
        {
            t = Trang().Replace(System.Net.WebUtility.HtmlDecode(t), " ").Trim();
            // Nhật ký in dữ liệu trước/sau; bản cũ xếp trường theo độ dài tên, bản mới theo chữ cái.
            if (t.StartsWith("Trước: ")) t = "Trước: " + string.Join('|', Regex.Split(t, @", |[{}]|Sau: ").Order(StringComparer.Ordinal));
            // Dữ liệu JSON trong trang: chỉ so nội dung, không so thứ tự khóa.
            if (t.StartsWith('{') && ra.Count > 0 && ra[^1].Contains("application/json"))
                try { ra.AddRange(Regex.Split(NenTang.ChuanHoaJson.Ghi(NenTang.ChuanHoaJson.Doc(t)), "(?<=,)")); return; }
                catch (System.Text.Json.JsonException) { }
            if (t.Length > 0) ra.Add(t);
        }
        // Hình mã QR: cùng nội dung nhưng hai thư viện có thể chọn mẫu che khác nhau; nội dung mã kiểm tra riêng bằng bộ đọc QR.
        s = Regex.Replace(s, @"(<path[^>]*class=""qrline""[^>]* d="")[^""]*", "$1X");
        foreach (Match m in The().Matches(s))
        {
            Chu(s[vt..m.Index]);
            vt = m.Index + m.Length;
            var t = m.Value;
            if (t.StartsWith("<!--")) continue;
            if (t.StartsWith("</") || t.StartsWith("<!")) { ra.Add(t.ToLowerInvariant()); continue; }
            var ten = Regex.Match(t, @"^<([a-zA-Z0-9-]+)").Groups[1].Value;
            var than = t[(ten.Length + 1)..^1].TrimEnd('/');
            var ds = Tt().Matches(than).Select(x => (K: x.Groups[1].Value, V: x.Groups[2].Success ? x.Groups[2].Value.Trim('"', '\'') : ""))
                .Select(x => x.K + "=" + Trang().Replace(System.Net.WebUtility.HtmlDecode(x.V), " ").Trim()).Distinct().Order(StringComparer.Ordinal);
            ra.Add($"<{ten} {string.Join(' ', ds)}>");
        }
        Chu(s[vt..]);
        return ra;
    }

    /// <summary>Vài chỗ khác đầu tiên giữa hai danh sách dòng (so theo dãy con chung dài nhất trong cửa sổ).</summary>
    public static List<string> Khac(List<string> cu, List<string> moi, int toiDa = 12)
    {
        var ra = new List<string>();
        int i = 0, j = 0;
        while ((i < cu.Count || j < moi.Count) && ra.Count < toiDa)
        {
            if (i < cu.Count && j < moi.Count && cu[i] == moi[j]) { i++; j++; continue; }
            var gap = false;
            for (var d = 1; d < 400 && !gap; d++)
                for (var a = 0; a <= d && !gap; a++)
                {
                    var b = d - a;
                    if (i + a >= cu.Count || j + b >= moi.Count || cu[i + a] != moi[j + b]) continue;
                    if (i + a + 1 < cu.Count && j + b + 1 < moi.Count && cu[i + a + 1] != moi[j + b + 1]) continue;
                    for (var k = 0; k < a; k++) ra.Add("  cũ : " + Cat(cu[i + k]));
                    for (var k = 0; k < b; k++) ra.Add("  mới: " + Cat(moi[j + k]));
                    (i, j, gap) = (i + a, j + b, true);
                }
            if (gap) continue;
            for (var k = 0; k < 4; k++) { if (i + k < cu.Count) ra.Add("  cũ : " + Cat(cu[i + k])); if (j + k < moi.Count) ra.Add("  mới: " + Cat(moi[j + k])); }
            break;
        }
        return ra;
    }

    private static string Cat(string s) => s.Length > 260 ? s[..260] + "…" : s;
}
