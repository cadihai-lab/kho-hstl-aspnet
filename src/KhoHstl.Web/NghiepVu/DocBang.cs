using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using KhoHstl.DuLieu;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Đọc bảng tính ở mọi định dạng thường gặp, nhận diện theo NỘI DUNG tệp chứ không chỉ theo đuôi tên: Excel 2007 trở lên (có macro thì chỉ
/// đọc dữ liệu), Excel 97–2003, OpenDocument (.ods), CSV/TSV/TXT, trang HTML đặt đuôi .xls, "XML Spreadsheet 2003".
/// Kết quả: từng trang tính với (số dòng người dùng thấy khi mở tệp, các ô).
/// </summary>
public static partial class DocBang
{
    public const int TOI_DA_COT = 200;
    public const int TOI_DA_DONG = 20000;
    private const string MO_TA = "Excel (.xlsx, .xlsm, .xls), LibreOffice/WPS (.ods), CSV/TXT";

    public sealed record Trang(string Ten, List<(int So, List<object?> O)> Dong);

    [GeneratedRegex(@"<!--.*?-->|<(/?)([a-zA-Z][^\s/>]*)([^>]*)>|[^<]+|<", RegexOptions.Singleline)] private static partial Regex TheHtml();
    [GeneratedRegex(@"colspan\s*=\s*[""']?\s*(\d+)", RegexOptions.IgnoreCase)] private static partial Regex GopCot();
    [GeneratedRegex(@"[ \t\r\f\v\xa0]+")] private static partial Regex Trong();
    [GeneratedRegex(@"^\s*<\?xml[^>]*\?>")] private static partial Regex KhaiBaoXml();

    public static List<Trang> Doc(byte[] nd, string tenTep = "")
    {
        if (nd.Length == 0) throw new LoiNghiepVu("Tệp trống (0 byte).");
        var ten = tenTep.ToLowerInvariant();
        if (nd.AsSpan().StartsWith("PK\u0003\u0004"u8)) return DocZip(nd);
        if (nd.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xd0, 0xcf, 0x11, 0xe0, 0xa1, 0xb1, 0x1a, 0xe1])) return DocXls(nd);
        var chu = GiaiMa(nd);
        var dau = chu[..Math.Min(4096, chu.Length)];
        var d = dau.TrimStart('\ufeff', ' ', '\r', '\n', '\t').ToLowerInvariant();
        if (d.StartsWith("<?xml", StringComparison.Ordinal) || d.StartsWith("<workbook", StringComparison.Ordinal))
            return dau.Contains("urn:schemas-microsoft-com:office:spreadsheet", StringComparison.Ordinal) ? DocXml2003(chu)
                : throw new LoiNghiepVu("Tệp XML này không phải bảng tính Excel. Hãy mở bằng Excel rồi lưu lại dạng .xlsx.");
        if (chu.AsSpan(0, Math.Min(200000, chu.Length)).Contains("<table", StringComparison.OrdinalIgnoreCase)
            && (new[] { "<html", "<table", "<!doctype", "<meta", "<style" }.Any(x => d.Contains(x, StringComparison.Ordinal)) || new[] { ".xls", ".htm", ".html" }.Any(ten.EndsWith)))
            return DocHtml(chu);
        if (new[] { ".pdf", ".doc", ".docx", ".jpg", ".png" }.Any(ten.EndsWith) || chu.AsSpan(0, Math.Min(2000, chu.Length)).Contains('\0'))
            throw new LoiNghiepVu($"Đây không phải tệp bảng tính. Hãy chọn tệp Excel ({MO_TA}).");
        return DocChu(chu);
    }

    private static List<Trang> TuExcel(byte[] nd) => [.. BangExcel.DocTrang(nd, boTrangAn: true).Select(t =>
        new Trang(t.Ten, [.. t.Dong.Take(TOI_DA_DONG).Select((r, i) => (i + 1, r.Take(TOI_DA_COT).ToList()))]))];

    private static List<Trang> DocZip(byte[] nd)
    {
        ZipArchive z;
        try { z = new ZipArchive(new MemoryStream(nd)); }
        catch (InvalidDataException) { throw new LoiNghiepVu("Tệp bị hỏng hoặc tải lên chưa hết. Mở lại bằng Excel, lưu lại rồi thử lần nữa."); }
        using (z)
        {
            string Chu(string ten)
            {
                using var s = new StreamReader(z.GetEntry(ten)!.Open());
                return s.ReadToEnd();
            }
            if (z.GetEntry("mimetype") is not null && Chu("mimetype").StartsWith("application/vnd.oasis.opendocument.spreadsheet", StringComparison.Ordinal)) return DocOds(Chu("content.xml"));
            if (z.GetEntry("xl/workbook.bin") is not null)
                throw new LoiNghiepVu("Tệp dạng Excel nhị phân (.xlsb) chưa đọc được. Mở bằng Excel, chọn Lưu thành (Save As) kiểu 'Excel Workbook (*.xlsx)' rồi tải lên lại.");
            if (z.GetEntry("xl/workbook.xml") is null)
                throw new LoiNghiepVu(z.GetEntry("word/document.xml") is not null ? "Đây là tệp Word, không phải Excel. Hãy chọn tệp Excel."
                    : $"Tệp nén này không phải bảng tính Excel. Hãy chọn tệp Excel ({MO_TA}).");
        }
        try { return TuExcel(nd); }
        catch (Exception e) when (e is not LoiNghiepVu) { throw new LoiNghiepVu("Không đọc được tệp Excel (tệp có thể bị hỏng). Mở bằng Excel, lưu lại rồi thử lần nữa."); }
    }

    private static List<Trang> DocXls(byte[] nd)
    {
        var dau = nd.AsSpan(0, Math.Min(200000, nd.Length));
        if (dau.IndexOf(Encoding.Unicode.GetBytes("EncryptedPackage")) >= 0)
            throw new LoiNghiepVu("Tệp đang đặt mật khẩu. Mở bằng Excel, bỏ mật khẩu (File > Info > Protect Workbook), lưu lại rồi tải lên.");
        try { return TuExcel(nd); }
        catch (Exception)
        {
            throw new LoiNghiepVu(dau.IndexOf(Encoding.Unicode.GetBytes("WordDocument")) >= 0 ? "Đây là tệp Word, không phải Excel. Hãy chọn tệp Excel."
                : "Không đọc được tệp .xls (tệp hỏng hoặc có mật khẩu). Mở bằng Excel, lưu lại dạng .xlsx rồi tải lên.");
        }
    }

    /// <summary>XML do người dùng gửi: cấm khai báo DTD để không nạp thực thể ngoài.</summary>
    private static XElement Xml(string s, string loi)
    {
        try
        {
            using var r = XmlReader.Create(new StringReader(s), new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XElement.Load(r, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException) { throw new LoiNghiepVu(loi); }
    }

    private static object? Ngay(string s) => DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : s;
    private static object? So(string? s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : s;

    private static List<Trang> DocOds(string xml)
    {
        XNamespace t = "urn:oasis:names:tc:opendocument:xmlns:table:1.0", o = "urn:oasis:names:tc:opendocument:xmlns:office:1.0", x = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
        object? GiaTri(XElement e) => (string?)e.Attribute(o + "value-type") switch
        {
            "float" or "percentage" or "currency" => So((string?)e.Attribute(o + "value")),
            "date" => Ngay((string?)e.Attribute(o + "date-value") ?? ""),
            "boolean" => (string?)e.Attribute(o + "boolean-value") == "true",
            _ => string.Join('\n', e.Descendants(x + "p").Select(p => p.Value)) is { Length: > 0 } s ? s : null,
        };
        int Lap(XElement e, string ten) => int.TryParse((string?)e.Attribute(t + ten), out var n) ? Math.Max(1, n) : 1;
        var ra = new List<Trang>();
        foreach (var bang in Xml(xml, "Tệp .ods bị hỏng. Mở lại, lưu lại rồi thử lần nữa.").Descendants(t + "table"))
        {
            var (dong, so) = (new List<(int, List<object?>)>(), 0);
            foreach (var r in bang.Descendants(t + "table-row"))
            {
                var lap = Lap(r, "number-rows-repeated");
                var gt = new List<object?>();
                foreach (var c in r.Elements().Where(c => c.Name == t + "table-cell" || c.Name == t + "covered-table-cell"))
                {
                    gt.AddRange(Enumerable.Repeat(GiaTri(c), Math.Min(Lap(c, "number-columns-repeated"), TOI_DA_COT)));
                    if (gt.Count >= TOI_DA_COT) break;
                }
                while (gt.Count > 0 && gt[^1] is null) gt.RemoveAt(gt.Count - 1);
                if (gt.Count > 0) for (var i = 1; i <= Math.Min(lap, 50); i++) dong.Add((so + i, [.. gt.Take(TOI_DA_COT)]));
                so = (int)Math.Min((long)so + lap, int.MaxValue / 2);
                if (so > TOI_DA_DONG) break;
            }
            ra.Add(new((string?)bang.Attribute(t + "name") ?? "Trang 1", dong));
        }
        return ra;
    }

    private static List<Trang> DocXml2003(string chu)
    {
        XNamespace n = "urn:schemas-microsoft-com:office:spreadsheet";
        var ra = new List<Trang>();
        foreach (var ws in Xml(KhaiBaoXml().Replace(chu.TrimStart('\ufeff'), "").TrimStart(), "Tệp XML bảng tính bị hỏng. Mở bằng Excel, lưu lại dạng .xlsx.").DescendantsAndSelf(n + "Worksheet"))
        {
            var (dong, so) = (new List<(int, List<object?>)>(), 0);
            foreach (var r in ws.Descendants(n + "Row"))
            {
                so = int.TryParse((string?)r.Attribute(n + "Index"), out var i) ? i : so + 1;
                var gt = new List<object?>();
                foreach (var c in r.Elements(n + "Cell"))
                {
                    var j = int.TryParse((string?)c.Attribute(n + "Index"), out var k) ? k : gt.Count + 1;
                    if (j > TOI_DA_COT) break;
                    while (gt.Count < j - 1) gt.Add(null);
                    var d = c.Element(n + "Data");
                    gt.Add(d is null ? null : (string?)d.Attribute(n + "Type") switch
                    {
                        "Number" => So(d.Value), "DateTime" => Ngay(d.Value[..Math.Min(19, d.Value.Length)]), _ => d.Value,
                    });
                }
                if (gt.Any(v => v is not (null or ""))) dong.Add((so, gt));
            }
            ra.Add(new((string?)ws.Attribute(n + "Name") ?? "Trang 1", dong));
        }
        return ra;
    }

    private static List<Trang> DocHtml(string chu)
    {
        var bang = new List<List<List<object?>>>();
        List<object?>? dong = null;
        StringBuilder? o = null;
        var gop = 1;
        foreach (Match m in TheHtml().Matches(chu))
        {
            if (!m.Groups[2].Success)
            {
                if (!m.Value.StartsWith("<!--", StringComparison.Ordinal)) o?.Append(WebUtility.HtmlDecode(m.Value));
                continue;
            }
            switch ((m.Groups[1].Value, m.Groups[2].Value.ToLowerInvariant()))
            {
                case ("", "table"): bang.Add([]); break;
                case ("", "tr") when bang.Count > 0: dong = []; break;
                case ("", "td" or "th") when dong is not null:
                    o = new();
                    gop = GopCot().Match(m.Groups[3].Value) is { Success: true } g && int.TryParse(g.Groups[1].Value, out var so) ? Math.Clamp(so, 1, 50) : 1;
                    break;
                case ("", "br"): o?.Append('\n'); break;
                case ("/", "td" or "th") when o is not null && dong is not null:
                    dong.Add(Trong().Replace(o.ToString(), " ").Trim() is { Length: > 0 } s ? s : null);
                    dong.AddRange(new object?[gop - 1]);
                    o = null;
                    break;
                case ("/", "tr") when dong is not null && bang.Count > 0:
                    bang[^1].Add(dong);
                    dong = null;
                    break;
            }
        }
        var ra = new List<Trang>();
        for (var i = 0; i < bang.Count; i++)
            if (bang[i].Count > 0) ra.Add(new($"Bảng {i + 1}", [.. bang[i].Take(TOI_DA_DONG).Select((r, j) => (j + 1, r.Take(TOI_DA_COT).ToList()))]));
        return ra.Count > 0 ? ra : throw new LoiNghiepVu("Không thấy bảng nào trong tệp. Hãy mở bằng Excel, lưu lại dạng .xlsx.");
    }

    private static string GiaiMa(byte[] nd)
    {
        if (nd.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xef, 0xbb, 0xbf])) return Encoding.UTF8.GetString(nd, 3, nd.Length - 3);
        if (nd.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xff, 0xfe])) return Encoding.Unicode.GetString(nd, 2, nd.Length - 2);
        if (nd.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xfe, 0xff])) return Encoding.BigEndianUnicode.GetString(nd, 2, nd.Length - 2);
        var mau = nd.AsSpan(0, Math.Min(2000, nd.Length));
        if (mau.Count((byte)0) > mau.Length / 4) return (mau.Length > 1 && mau[1] == 0 ? Encoding.Unicode : Encoding.BigEndianUnicode).GetString(nd); // UTF-16 không có BOM
        try { return new UTF8Encoding(false, true).GetString(nd); }
        catch (DecoderFallbackException) { return CodePagesEncodingProvider.Instance.GetEncoding(1258)!.GetString(nd).Normalize(NormalizationForm.FormC); } // Windows tiếng Việt
    }

    /// <summary>Dấu phân cách: dấu có số lần xuất hiện đều nhau nhất ở các dòng đầu; không có thì dấu gặp nhiều nhất.</summary>
    private static char DauNgan(string chu)
    {
        var dong = chu.Split('\n').Take(20).Select(x => x.TrimEnd('\r')).Where(x => x.Length > 0).ToList();
        if (dong.Count == 0) return ',';
        return new[] { ',', ';', '\t', '|' }.Select(d => (d, Dem: dong.ConvertAll(x => x.Count(c => c == d))))
            .OrderByDescending(x => x.Dem.Min() > 0).ThenByDescending(x => x.Dem.GroupBy(n => n).Where(g => g.Key > 0).Select(g => g.Count()).DefaultIfEmpty(0).Max())
            .ThenByDescending(x => x.Dem.Sum()).First() is { } kq && kq.Dem.Sum() > 0 ? kq.d : ',';
    }

    private static List<Trang> DocChu(string chu)
    {
        chu = chu.TrimStart('\ufeff');
        var dong = BangExcel.DocCsv(chu, DauNgan(chu)).Take(TOI_DA_DONG)
            .Select((r, i) => (i + 1, r.Take(TOI_DA_COT).Select(c => string.IsNullOrWhiteSpace(c) ? null : (object?)c).ToList())).ToList();
        if (!dong.Any(d => d.Item2.Any(c => c is not null))) throw new LoiNghiepVu("Tệp trống, không có dòng dữ liệu.");
        return [new("CSV", dong)];
    }
}
