using DocumentFormat.OpenXml.Wordprocessing;
using KhoHstl.DuLieu;
using static KhoHstl.In.TepWord;

namespace KhoHstl.In;

/// <summary>
/// Gáy dán cho hồ sơ và cho hộp, cặp, xuất ra tệp Word khổ A4 để in, cắt, dán (người dùng yêu cầu 30/12/2026: hồ sơ rộng tối đa 5 cm, hộp tối đa 10 cm).
/// Từ trên xuống (yêu cầu 31/12/2026): tên đơn vị, mã QR, tên hồ sơ (chữ lớn nhất), năm, thời hạn bảo quản. Năm phần chia theo tỷ lệ chiều cao,
/// chữ mỗi phần tự chọn cỡ lớn nhất còn vừa ô. Mã QR chứa đúng mã hồ sơ, số hộp như nhãn đang dùng. Gáy hẹp thì tên xoay dọc.
/// </summary>
public static class Gay
{
    /// <summary>Ma: nội dung QR. ChuNho: chữ đứng trước mã ("Hộp số").</summary>
    public sealed record Nhan(string Ma, string DonViCha, string DonVi, string ChuNho, string TieuDe, string Nam, string ThoiHan);
    public sealed record Loai(string Ten, double RongToiThieu, double RongToiDa, double RongMacDinh, double QrToiDa, double CoChuToiDa);

    public static readonly Loai HO_SO = new("hồ sơ", 1.5, 5, 5, 32, 28), HOP = new("hộp", 3, 10, 10, 45, 36);
    public const double CAO_TOI_THIEU = 10, CAO_TOI_DA = 27, CAO_MAC_DINH = 25;
    private const double LE_TRANG = 8, LE_SAT = 5, HO_CAT = 2, RONG_XOAY = 3; // mm, mm, cm
    private const string MAU = "AE1C3F", TRONG = "…………"; // đỏ bộ nhận diện; chỗ trống để ghi tay

    public static byte[] Tao(IReadOnlyList<Nhan> ds, Loai loai, double rong, double cao)
    {
        if (!(rong >= loai.RongToiThieu && rong <= loai.RongToiDa)) throw new LoiNghiepVu($"Gáy {loai.Ten} rộng từ {Cm(loai.RongToiThieu)} đến {Cm(loai.RongToiDa)} cm.");
        if (!(cao >= CAO_TOI_THIEU && cao <= CAO_TOI_DA)) throw new LoiNghiepVu($"Gáy cao từ {Cm(CAO_TOI_THIEU)} đến {Cm(CAO_TOI_DA)} cm.");
        if (ds.Count == 0) throw new LoiNghiepVu($"Chưa chọn {loai.Ten} nào có mã để in gáy.");
        var (r, c, xoay) = (rong * 10, cao * 10, rong < RONG_XOAY);
        // Bình thường chừa khe giữa hai gáy để cắt. Xếp sát, chung đường cắt mà được nhiều gáy hơn thì xếp sát: 4 gáy 5 cm hoặc 2 gáy 10 cm một hàng.
        var (thua, sat) = ((int)((210 - 2 * LE_TRANG + HO_CAT) / (r + HO_CAT)), (int)((210 - 2 * LE_SAT) / r));
        var (motHang, ho, leNgang) = sat > thua ? (sat, 0, LE_SAT) : (Math.Max(1, thua), HO_CAT, LE_TRANG);
        var hangMotTrang = Math.Max(1, (int)((297 - 2 * LE_TRANG + HO_CAT) / (c + HO_CAT + 1)));
        var qr = Math.Min(Math.Min(r - 4, loai.QrToiDa), c * 0.24);
        double hDonVi = c * (xoay ? 0.22 : 0.14), hQr = qr + 4 + c * 0.06, hNam = c * 0.09, hThoiHan = c * 0.11, hTen = c - hDonVi - hQr - hNam - hThoiHan;
        var tep = new TepWord($"Gáy {loai.Ten}");
        foreach (var (o, i) in ds.Chunk(motHang).Select((o, i) => (o, i)))
        {
            if (i > 0) { if (i % hangMotTrang == 0) tep.Than.Append(DoanMong(true)); else tep.Than.Append(DoanMong(), new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Line = TwipPt(5).ToString(), LineRule = LineSpacingRuleValues.Exact }))); }
            var b = Bang(ho > 0 ? Enumerable.Range(0, o.Length * 2 - 1).Select(j => j % 2 == 0 ? Twip(r) : Twip(ho)) : o.Select(_ => Twip(r)), false, Twip(1));
            void Them(double h, int thu, Func<Nhan, IEnumerable<Paragraph>> nd, bool doc = false)
            {
                var d = Dong(caoMm: h, dungCao: true);
                for (var j = 0; j < o.Length; j++)
                {
                    if (j > 0 && ho > 0) { var x = O(Twip(ho)); x.Append(new Paragraph()); d.Append(x); }
                    var n = O(Twip(r), vien: Vien(thu));
                    var tt = n.TableCellProperties!;
                    if (thu == 0) tt.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = MAU });
                    if (doc) tt.Append(new TextDirection { Val = TextDirectionValues.BottomToTopLeftToRight });
                    tt.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });
                    n.Append(nd(o[j]));
                    d.Append(n);
                }
                b.Append(d);
            }
            var (w, wDoc) = (Pt(r - (xoay ? 4.5 : 5)), Pt(r - 3));
            var coTen = xoay ? 20 : Math.Min(loai.CoChuToiDa, r / 4 + 14); // cùng khổ gáy thì tên dài ngắn vẫn gần cỡ nhau
            Them(hDonVi, 0, n => xoay ? DonVi(n, Pt(hDonVi - 4), wDoc, 13) : DonVi(n, w, Pt(hDonVi - 3), Math.Max(16, r / 3.4)), xoay);
            Them(hQr, 1, n =>
            {
                var ma = $"{n.ChuNho} {n.Ma}".Trim();
                return [new(CachDoan(JustificationValues.Center, 0, 2), tep.Qr(n.Ma, qr)), .. Vua(ma, w, Pt(c * 0.06), loai == HOP ? 24 : 11, 5)];
            });
            Them(hTen, 2, n => xoay ? Vua(n.TieuDe, Pt(hTen - 6), wDoc, coTen, 9) : Vua(n.TieuDe, w, Pt(hTen - 6), coTen, 9), xoay);
            Them(hNam, 3, n => [.. Vua("Năm", w, Pt(hNam * 0.36), Math.Max(11, r / 6), 6, false), .. Vua(n.Nam == "" ? TRONG : n.Nam, w, Pt(hNam * 0.6), coTen * 0.8, 7)]);
            Them(hThoiHan, 4, n => [.. Vua(r < 25 ? "Thời hạn".Replace(' ', LIEN) : "Thời hạn bảo quản".Replace(' ', LIEN), w, Pt(hThoiHan * 0.36), Math.Max(11, r / 6), 6, false), .. Vua(n.ThoiHan == "" ? TRONG : n.ThoiHan.Replace(' ', LIEN).Replace("," + LIEN, ", "), w, Pt(hThoiHan * 0.52), coTen * 0.8, 6)]);
            tep.Than.Append(b);
        }
        tep.Than.Append(DoanMong());
        return tep.Xong(false, LE_TRANG, leNgang);
    }

    /// <summary>Tên ghi trên gáy hộp: gộp các hồ sơ cùng một loại việc (bỏ phần ngày, số ở cuối), nhiều hồ sơ nhất đứng trước.</summary>
    public static string TenGop(IReadOnlyList<string> tieuDe)
    {
        const int TOI_DA = 4;
        var nhom = tieuDe.Select(BoSo).GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => (Ten: g.Key, So: g.Count())).ToList();
        if (nhom.Count <= TOI_DA) return string.Join("; ", nhom.Select(n => n.Ten));
        var tu = nhom.Select(n => n.Ten.Split(' ')).ToList();
        var chung = tu[0].TakeWhile((x, i) => tu.All(t => i < t.Length && t[i] == x)).ToList();
        if (chung.Count > 2) return $"{string.Join(' ', chung).TrimEnd(',', '-', ' ')} ({tieuDe.Count} hồ sơ)";
        return $"{string.Join("; ", nhom.Take(TOI_DA).Select(n => n.Ten))} và {nhom.Skip(TOI_DA).Sum(n => n.So)} hồ sơ khác";
    }

    public static string KhoangNam(int? tu, int? den) => den is null ? "" : tu is null || tu >= den ? $"{den}" : $"{tu} – {den}";

    private static readonly HashSet<string> TU_THUA = ["ngày", "tháng", "năm", "quý", "số", "từ", "đến", "tập", "kỳ", "-", "–", "("];
    private static string BoSo(string s)
    {
        var tu = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).TakeWhile(t => !t.Any(char.IsAsciiDigit)).ToList();
        while (tu.Count > 0 && TU_THUA.Contains(tu[^1].ToLowerInvariant())) tu.RemoveAt(tu.Count - 1);
        return tu.Count == 0 ? s.Trim() : string.Join(' ', tu).TrimEnd(',', ';', ':', '-', ' ');
    }

    private static string Cm(double x) => x.ToString("0.#", new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = "," });
    private const double THEM = 6; // điểm: một từ dài (như ngày 02/01/2023) được lấn vào lề trong của ô
    private const char LIEN = '\u00A0'; // dấu cách không ngắt dòng: "20 năm" luôn đi liền
    private static double Pt(double mm) => mm / 25.4 * 72;

    /// <summary>Khung ngoài liền, các phần bên trong ngăn bằng nét mảnh.</summary>
    private static TableCellBorders Vien(int thu)
    {
        var tren = thu == 0 ? new TopBorder { Val = BorderValues.Single, Size = 6 } : thu >= 2 ? new TopBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" } : new TopBorder { Val = BorderValues.Nil };
        var duoi = thu == 4 ? new BottomBorder { Val = BorderValues.Single, Size = 6 } : thu >= 1 ? new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" } : new BottomBorder { Val = BorderValues.Nil };
        return new(tren, new LeftBorder { Val = BorderValues.Single, Size = 6 }, duoi, new RightBorder { Val = BorderValues.Single, Size = 6 });
    }

    private static IEnumerable<Paragraph> DonVi(Nhan n, double w, double h, double co) =>
        n.DonViCha == "" ? Vua(n.DonVi, w, h, co, 6, mau: "FFFFFF") : [.. Vua(n.DonViCha, w, h * 0.42, co * 0.7, 5, false, "FFFFFF"), .. Vua(n.DonVi, w, h * 0.56, co, 6, mau: "FFFFFF")];

    /// <summary>Một đoạn canh giữa, cỡ chữ lớn nhất (điểm) còn vừa khung w x h; nhỏ nhất vẫn không vừa thì cắt bớt.</summary>
    private static List<Paragraph> Vua(string s, double w, double h, double lon, double nho, bool dam = true, string? mau = null)
    {
        var co = Math.Floor(lon * 2) / 2;
        while (co > nho && !VuaKhung(s, w, h, co)) co -= 0.5;
        if (!VuaKhung(s, w, h, co, false))
        {
            var n = s.Length;
            while (n > 1 && !VuaKhung(s[..n].TrimEnd() + "…", w, h, co, false)) n--;
            s = s[..n].TrimEnd() + "…";
        }
        var chu = Chu(s, co, dam);
        if (mau is not null) chu.RunProperties!.InsertBefore(new Color { Val = mau }, chu.RunProperties.GetFirstChild<FontSize>());
        return [new(CachDoan(JustificationValues.Center), chu)];
    }

    /// <summary>Xếp chữ thử theo bề rộng từng ký tự của Times New Roman đậm. chatTu: không chấp nhận một từ dài hơn cả dòng (sẽ bị bẻ giữa từ).</summary>
    private static bool VuaKhung(string s, double w, double h, double co, bool chatTu = true)
    {
        var (dong, x) = (1, 0.0);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(s, @"[^ \-]*-|[^ \-]+| +"))
        {
            var r = m.Value.Sum(Rong) * co / 1000;
            if (m.Value[0] == ' ') { x += r; continue; }
            if (r > w + THEM) { if (chatTu) return false; dong += (int)(r / w); x = r % w; continue; }
            if (x > 0 && x + r > w) { dong++; x = 0; }
            x += r;
        }
        return dong * co * 1.17 <= h;
    }

    private const string THUONG = "500556444556444333500556278333556278833556500556556444389333556500722500500444", HOA = "0722066707220722066706110778077803890500077806670944072207780611077807220556066707220722100007220722" + "0667";
    private static int Rong(char k)
    {
        var g = k is 'đ' ? 'd' : k is 'Đ' ? 'D' : k.ToString().Normalize(System.Text.NormalizationForm.FormD)[0];
        return g is >= 'a' and <= 'z' ? int.Parse(THUONG.AsSpan((g - 'a') * 3, 3)) + (k == g ? 0 : 30) : g is >= 'A' and <= 'Z' ? int.Parse(HOA.AsSpan((g - 'A') * 4, 4)) + (k == g ? 0 : 30)
            : k switch { ' ' or LIEN => 250, '-' => 333, '/' or '.' or ',' => 278, '…' => 1000, _ => 500 };
    }
}
