using DocumentFormat.OpenXml.Wordprocessing;
using KhoHstl.DuLieu;
using static KhoHstl.In.TepWord;

namespace KhoHstl.In;

/// <summary>
/// Gáy dán cho hồ sơ và cho hộp, xuất ra tệp Word khổ A4 để in, cắt, dán (người dùng yêu cầu 30/12/2026: hồ sơ rộng tối đa 5 cm, hộp tối đa 10 cm).
/// Mã QR chứa đúng mã hồ sơ, số hộp như nhãn đang dùng nên quét được ở mọi trang quét. Gáy hẹp thì chữ xoay dọc.
/// </summary>
public static class Gay
{
    /// <summary>Ma: nội dung QR. ChuNho: dòng nhỏ phía trên chữ lớn ("HỘP SỐ").</summary>
    public sealed record Nhan(string Ma, string ChuNho, string ChuLon, string TieuDe, string[] Dong);
    public sealed record Loai(string Ten, double RongToiThieu, double RongToiDa, double RongMacDinh, double CoChuToiDa);

    public static readonly Loai HO_SO = new("hồ sơ", 1.5, 5, 3, 14), HOP = new("hộp", 3, 10, 7, 40);
    public const double CAO_TOI_THIEU = 10, CAO_TOI_DA = 27, CAO_MAC_DINH = 25;
    private const double LE_TRANG = 8, HO = 2, RONG_XOAY = 3; // mm, mm, cm

    public static byte[] Tao(IReadOnlyList<Nhan> ds, Loai loai, double rong, double cao)
    {
        if (!(rong >= loai.RongToiThieu && rong <= loai.RongToiDa)) throw new LoiNghiepVu($"Gáy {loai.Ten} rộng từ {Cm(loai.RongToiThieu)} đến {Cm(loai.RongToiDa)} cm.");
        if (!(cao >= CAO_TOI_THIEU && cao <= CAO_TOI_DA)) throw new LoiNghiepVu($"Gáy cao từ {Cm(CAO_TOI_THIEU)} đến {Cm(CAO_TOI_DA)} cm.");
        if (ds.Count == 0) throw new LoiNghiepVu($"Chưa chọn {loai.Ten} nào có mã để in gáy.");
        var (r, c) = (rong * 10, cao * 10);
        var motHang = Math.Max(1, (int)((210 - 2 * LE_TRANG + HO) / (r + HO)));
        var hangMotTrang = Math.Max(1, (int)((297 - 2 * LE_TRANG + HO) / (c + HO + 1)));
        var qr = Math.Min(r - 2, loai == HOP ? 45 : 32);
        var tep = new TepWord($"Gáy {loai.Ten}");
        foreach (var (o, i) in ds.Chunk(motHang).Select((o, i) => (o, i)))
        {
            if (i > 0) { if (i % hangMotTrang == 0) tep.Than.Append(DoanMong(true)); else tep.Than.Append(DoanMong(), new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Line = TwipPt(5).ToString(), LineRule = LineSpacingRuleValues.Exact }))); }
            var b = Bang(Enumerable.Range(0, o.Length * 2 - 1).Select(j => j % 2 == 0 ? Twip(r) : Twip(HO)), false, Twip(1));
            var (tren, duoi) = (Dong(caoMm: qr + 3, dungCao: true), Dong(caoMm: c - qr - 3, dungCao: true));
            for (var j = 0; j < o.Length; j++)
            {
                if (j > 0) foreach (var d in new[] { tren, duoi }) { var x = O(Twip(HO)); x.Append(new Paragraph()); d.Append(x); }
                var a = O(Twip(r), vien: InWord.Vien(BorderValues.Single, 4, duoi: false), doc: TableVerticalAlignmentValues.Bottom);
                a.Append(new Paragraph(CachDoan(JustificationValues.Center), tep.Qr(o[j].Ma, qr)));
                tren.Append(a);
                var xoay = rong < RONG_XOAY;
                var n = O(Twip(r), vien: InWord.Vien(BorderValues.Single, 4, tren: false), huong: xoay ? TextDirectionValues.BottomToTopLeftToRight : null, doc: xoay ? TableVerticalAlignmentValues.Center : null);
                n.Append(xoay ? ChuDoc(o[j], r, c - qr - 3) : ChuNgang(o[j], r, loai));
                duoi.Append(n);
            }
            b.Append(tren, duoi);
            tep.Than.Append(b);
        }
        tep.Than.Append(DoanMong());
        return tep.Xong(false, LE_TRANG, LE_TRANG);
    }

    private static string Cm(double x) => x.ToString("0.#", new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = "," });
    private static double Pt(double mm) => mm / 25.4 * 72;
    private static string Cat(string s, int n) => s.Length <= n ? s : s[..Math.Max(1, n - 1)].TrimEnd() + "…";

    private static IEnumerable<Paragraph> ChuNgang(Nhan n, double rongMm, Loai loai)
    {
        var rong = Pt(rongMm - 3);
        // Chữ lớn vừa một dòng nếu được; mã dài quá thì xuống dòng ở dấu gạch.
        var co = Math.Clamp(Math.Floor(rong / (Math.Max(1, n.ChuLon.Length) * 0.66)), loai == HOP ? 14 : 11, loai.CoChuToiDa);
        var nho = Math.Clamp(rongMm / 5 + 3, 9, 14);
        if (n.ChuNho != "") yield return new(CachDoan(JustificationValues.Center, 4), Chu(n.ChuNho, nho, dam: true));
        yield return new(CachDoan(JustificationValues.Center, 2, 6), Chu(n.ChuLon, co, dam: true));
        if (n.TieuDe != "") yield return new(CachDoan(JustificationValues.Center, 2, 8), Chu(Cat(n.TieuDe, 350), nho));
        foreach (var d in n.Dong) yield return new(CachDoan(JustificationValues.Center, 2, 3), Chu(d, nho, dam: loai == HOP));
    }

    private static IEnumerable<Paragraph> ChuDoc(Nhan n, double rongMm, double daiMm)
    {
        // Mỗi dòng chạy dọc theo gáy; bề rộng gáy chứa được mấy dòng thì tiêu đề dùng phần còn lại sau dòng mã và dòng cuối.
        var dong = Math.Max(3, (int)(Pt(rongMm - 1) / 12.5));
        var kyTu = (int)(Pt(daiMm - 4) / 4.9);
        yield return new(CachDoan(JustificationValues.Left), Chu($"{n.ChuNho} {n.ChuLon}".Trim(), 11, dam: true));
        if (n.TieuDe != "") yield return new(CachDoan(JustificationValues.Left), Chu(Cat(n.TieuDe, kyTu * (dong - 2)), 10));
        yield return new(CachDoan(JustificationValues.Left), Chu(Cat(string.Join(" · ", n.Dong), kyTu), 9));
    }
}
