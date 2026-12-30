using System.IO.Compression;
using System.Xml.Linq;

namespace KhoHstl.DoiChieu;

/// <summary>Đọc nội dung các ô của tệp .xlsx thành từng dòng chữ để so.</summary>
public static class BangTinh
{
    public static List<string> Doc(byte[] b)
    {
        using var z = new ZipArchive(new MemoryStream(b));
        XDocument? X(string t) { if (z.GetEntry(t) is not { } e) return null; using var s = e.Open(); return XDocument.Load(s); }
        XNamespace n = "http://schemas.openxmlformats.org/spreadsheetml/2006/main", r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var chung = X("xl/sharedStrings.xml")?.Root!.Elements(n + "si").Select(e => string.Concat(e.Descendants(n + "t").Select(t => t.Value))).ToList() ?? [];
        var lk = X("xl/_rels/workbook.xml.rels")!.Root!.Elements().ToDictionary(e => e.Attribute("Id")!.Value, e => e.Attribute("Target")!.Value.TrimStart('/'));
        var ra = new List<string>();
        foreach (var s in X("xl/workbook.xml")!.Descendants(n + "sheet"))
        {
            ra.Add("[" + s.Attribute("name")!.Value + "]");
            var t = lk[s.Attribute(r + "id")!.Value];
            foreach (var c in X(t.StartsWith("xl/") ? t : "xl/" + t)!.Descendants(n + "c"))
            {
                var v = c.Attribute("t")?.Value switch
                {
                    "s" => chung[int.Parse(c.Element(n + "v")!.Value)],
                    "inlineStr" => string.Concat(c.Descendants(n + "t").Select(x => x.Value)),
                    _ => c.Element(n + "v")?.Value ?? "",
                };
                if (v != "" || c.Element(n + "f") is not null) ra.Add(c.Attribute("r")!.Value + "=" + (c.Element(n + "f")?.Value is { Length: > 0 } f ? "=" + f : v).ReplaceLineEndings("⏎"));
            }
        }
        return ra;
    }
}
