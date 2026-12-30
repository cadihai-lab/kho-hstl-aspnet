using System.Globalization;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Đọc sổ quản lý hồ sơ/tài liệu cũ (Excel). Giữ nguyên văn mọi giá trị để đối chiếu; chỉ chuyển đổi khi cách viết rõ ràng; không suy ra
/// thời hạn từ danh mục mới; dòng thiếu hoặc không đọc được thì đánh dấu "cần rà soát".
/// </summary>
public static partial class SoCu
{
    /// <summary>Tiêu đề cột của sổ cũ (không dấu, chữ thường) → trường.</summary>
    private static readonly Dictionary<string, string> COT = new()
    {
        ["stt"] = "stt", ["ngay thang nhap"] = "ngay_nhap", ["ngay nhap"] = "ngay_nhap", ["tai lieu cua don vi"] = "don_vi", ["don vi"] = "don_vi",
        ["hop/cap so"] = "hop", ["hop so"] = "hop", ["ho so so/don vi bao quan"] = "ho_so_so", ["ho so so"] = "ho_so_so",
        ["tieu de ho so/don vi bao quan"] = "tieu_de", ["tieu de ho so"] = "tieu_de",
        ["ngay thang bd - kt"] = "thoi_gian", ["ngay thang bd-kt"] = "thoi_gian", ["thoi gian"] = "thoi_gian",
        ["thoi han"] = "thoi_han", ["thoi han bao quan"] = "thoi_han", ["ngay cong viec ket thuc"] = "ngay_ket_thuc", ["so to"] = "so_to",
        ["gia so"] = "gia", ["ghi chu so tap"] = "ghi_chu", ["ghi chu"] = "ghi_chu",
    };
    private static readonly HashSet<string> LOI_EXCEL = ["#VALUE!", "#REF!", "#N/A", "#DIV/0!", "#NAME?", "#NUM!", "#NULL!"];

    [GeneratedRegex(@"[\s\u00a0]+")] private static partial Regex Trang();
    [GeneratedRegex(@"^([0-9]{1,2})/([0-9]{1,2})/([0-9]{4})\z")] private static partial Regex MauNgay();
    [GeneratedRegex(@"^([0-9]{1,2})/([0-9]{4})\z")] private static partial Regex MauThang();
    [GeneratedRegex(@"^([0-9]{4})\z")] private static partial Regex MauNam();
    [GeneratedRegex(@"^([0-9]{1,2})/([0-9]{1,2})\z")] private static partial Regex MauNgayThang();
    [GeneratedRegex(@"^([0-9]{1,2})\z")] private static partial Regex MauSo();
    [GeneratedRegex(@"\s+đến\s+", RegexOptions.IgnoreCase)] private static partial Regex Den();
    [GeneratedRegex(@"[.\s]+")] private static partial Regex ChamTrang();
    [GeneratedRegex(@"^0*([0-9]+)\s*(tờ)?\z")] private static partial Regex SoTo();
    [GeneratedRegex(@"^[\s,.'`^!/\-]*0*([0-9]+)[\s,.'`^!/\-]*\z")] private static partial Regex SoToThua();

    /// <summary>Ô ra chữ, gộp khoảng trắng.</summary>
    public static string Chu(object? v) => Trang().Replace(BangExcel.OChu(v), " ").Trim();
    public static bool LaNguyen(object? v) => v is double d && d == Math.Floor(d) && Math.Abs(d) < 1e15;

    /// <summary>Chuỗi chuẩn "dd/mm/yyyy", "mm/yyyy" hoặc "yyyy", và năm.</summary>
    public sealed record Moc(string Chu, int Nam);

    private static bool CoThat(int d, int m, int y) => y >= 1 && m is >= 1 and <= 12 && d >= 1 && d <= DateTime.DaysInMonth(y, m);

    /// <summary>Nhận 15/3/2013, 03/2024, T3/2024, 2024; "01/02" khi biết năm (vế đầu của "01/02 - 28/02/1996").</summary>
    public static Moc? DocMoc(string chu, int? nam = null)
    {
        var t = chu.Trim().ToLowerInvariant();
        if (t.StartsWith('t')) t = t[1..].Trim();
        static int S(Match m, int i) => int.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
        if (MauNgay().Match(t) is { Success: true } a) return CoThat(S(a, 1), S(a, 2), S(a, 3)) ? new($"{S(a, 1):00}/{S(a, 2):00}/{S(a, 3)}", S(a, 3)) : null;
        if (MauThang().Match(t) is { Success: true } b) return S(b, 1) is >= 1 and <= 12 ? new($"{S(b, 1):00}/{S(b, 2)}", S(b, 2)) : null;
        if (MauNam().Match(t) is { Success: true }) return new(t, int.Parse(t, CultureInfo.InvariantCulture));
        if (nam is not { } n) return null;
        if (MauNgayThang().Match(t) is { Success: true } c) return CoThat(S(c, 1), S(c, 2), n) ? new($"{S(c, 1):00}/{S(c, 2):00}/{n}", n) : null;
        return MauSo().Match(t) is { Success: true } e && S(e, 1) is >= 1 and <= 12 ? new($"{S(e, 1):00}/{n}", n) : null;
    }

    /// <summary>"01/01 - 30/01/1996", "11/9/2019 đến 14/5/2020", "2012-2014" → (bắt đầu, kết thúc) hoặc null.</summary>
    public static (Moc Bd, Moc Kt)? DocKhoang(string chu)
    {
        var p = Den().Replace(chu.Replace('–', '-').Replace('—', '-'), "-").Split('-').Select(x => x.Trim()).ToArray();
        if (p.Length == 1) return DocMoc(p[0]) is { } m ? (m, m) : null;
        if (p.Length != 2 || p.Any(x => x == "") || DocMoc(p[1]) is not { } sau) return null;
        return DocMoc(p[0], sau.Nam) is { } truoc ? (truoc, sau) : null;
    }

    /// <summary>Ô ngày → (nguyên văn, mốc); mốc null nếu không đọc được. Số 20000–80000 là ô ngày để định dạng General.</summary>
    public static (string Chu, Moc? Moc) NgayTuO(object? v)
    {
        static Moc M(DateTime d) => new(d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), d.Year);
        if (v is DateTime d) return (Chu(d), d < new DateTime(1900, 1, 2) ? null : M(d));
        if (v is double n and > 20000 and < 80000) { var m = M(DateTime.FromOADate(n)); return ($"{Chu(v)} (= {m.Chu})", m); }
        var c = Chu(v);
        return (c, c == "" ? null : DocMoc(c));
    }

    /// <summary>Chỉ nhận "N năm" và "Vĩnh viễn" (kể cả viết "05 năm", "15.năm").</summary>
    public static (string Loai, int? SoNam, string HienThi) DocThoiHan(string chu)
    {
        var (loai, nam) = DanhMuc.PhanTichThoiHan(ChamTrang().Replace(chu, " ").Trim(' ', '\'', '`', ','));
        return loai == K.VINH_VIEN ? (loai, null, "Vĩnh viễn") : loai == K.SO_NAM && nam is > 0 ? (loai, nam, $"{nam} năm") : (K.KHAC, null, chu);
    }

    /// <summary>"72 tờ" đọc thẳng; "19," hoặc "12^" đọc là 19, 12 nhưng báo rà soát.</summary>
    public static (int? So, bool BoKyTuThua) DocSoTo(object? v)
    {
        if (v is null or bool) return (null, false);
        if (LaNguyen(v)) return (double)v is > 0 and <= int.MaxValue ? ((int)(double)v, false) : (null, false);
        var chu = Chu(v).ToLowerInvariant();
        static int? N(Match m) => m.Success && int.TryParse(m.Groups[1].Value, out var n) && n > 0 ? n : null;
        if (N(SoTo().Match(chu)) is { } a) return (a, false);
        return N(SoToThua().Match(chu)) is { } b ? (b, true) : (null, false);
    }

    // ---------------- Đọc tệp ----------------

    /// <summary>Một dòng của tệp: giá trị thô theo tên trường, kèm số dòng trong Excel.</summary>
    public sealed class DongTep(int so) : Dictionary<string, object?>
    {
        public int So => so;
        public object? O(string ten) => TryGetValue(ten, out var v) ? v : null;
        public string Chu(string ten) => SoCu.Chu(O(ten));
    }

    public sealed record TrangSo(List<DongTep> Dong, int BoQua);

    /// <summary>Tên trang tính → các dòng hồ sơ và số dòng bỏ qua.</summary>
    public static Dictionary<string, TrangSo> DocTep(byte[] nd)
    {
        List<BangExcel.Trang> trang;
        try { trang = BangExcel.DocTrang(nd); }
        catch (Exception) { throw new LoiNghiepVu("Không đọc được tệp Excel (.xlsx)."); }
        var kq = new Dictionary<string, TrangSo>();
        foreach (var t in trang)
        {
            var i = -1;
            List<string?> ten = [];
            for (var k = 0; k < Math.Min(30, t.Dong.Count) && i < 0; k++)
            {
                ten = t.Dong[k].ConvertAll(c => c is string s ? COT.GetValueOrDefault(Chu(ChuViet.KhongDau(s))) : null);
                if (ten.Contains("tieu_de") && ten.OfType<string>().Distinct().Count() >= 4) i = k;
            }
            if (i < 0) continue;
            // Cột "Ngày tháng BĐ - KT" gộp 2 ô: ô trống ngay sau là phần kết thúc.
            for (var j = 1; j < ten.Count; j++) if (ten[j] is null && ten[j - 1] == "thoi_gian" && t.Dong[i][j] is (null or "")) ten[j] = "thoi_gian_kt";
            var (ds, boQua) = (new List<DongTep>(), 0);
            for (var k = i + 1; k < t.Dong.Count; k++)
            {
                var r = t.Dong[k];
                var d = new DongTep(k + 1);
                for (var j = 0; j < ten.Count && j < r.Count; j++) if (ten[j] is { } n) d[n] = r[j];
                var td = d.O("tieu_de");
                if (td is not string s || Chu(s) == "")
                {
                    // Dòng đánh số cột (1, 2, 3…), dòng trống hoặc dòng tiêu đề nhóm không có tiêu đề hồ sơ.
                    if (r.Take(ten.Count).Any(v => v is not (null or "")) && !LaNguyen(td)) boQua++;
                }
                else if (BangExcel.LaDongViDu(s)) boQua++;
                else ds.Add(d);
            }
            kq[t.Ten] = new(ds, boQua);
        }
        return kq.Count > 0 ? kq : throw new LoiNghiepVu("Không tìm thấy trang tính nào có dòng tiêu đề cột của sổ quản lý hồ sơ (cần ít nhất cột 'Tiêu đề hồ sơ/đơn vị bảo quản').");
    }

    private static string Cat(string s, int n) => s.Length > n ? s[..n] : s;

    /// <summary>Một dòng sổ cũ → hồ sơ chưa lưu, điểm cần rà soát, việc đã tự xử lý. Không chạm CSDL.</summary>
    public static (HoSo HoSo, List<string> RaSoat, List<string> GhiNhan) ChuyenDong(DongTep goc)
    {
        var (rs, gn) = (new List<string>(), new List<string>());
        var d = new DongTep(goc.So);
        foreach (var (k, v) in goc)
        {
            var loi = v is string s && LOI_EXCEL.Contains(s.Trim());
            d[k] = loi ? null : v;
            if (loi) rs.Add($"Ô '{k}' trong sổ cũ bị lỗi công thức ({((string)v!).Trim()}).");
        }
        var h = new HoSo { TieuDe = d.Chu("tieu_de"), GhiChu = d.Chu("ghi_chu") };

        // Thời hạn. Một số trang ghi thời hạn lệch sang ô thứ hai của cột "Ngày tháng BĐ - KT".
        var (th, ktRieng) = (d.Chu("thoi_han"), d.O("thoi_gian_kt"));
        if (th == "" && ktRieng is string x && Chu(x) != "" && DocThoiHan(Chu(x)).Loai != K.KHAC)
        {
            (th, ktRieng) = (Chu(x), null);
            gn.Add("Thời hạn ghi lệch sang ô thứ hai của cột 'Ngày tháng BĐ - KT'; đã lấy làm thời hạn.");
        }
        (h.ThoiHanLoai, h.ThoiHanSoNam, var hienThi) = DocThoiHan(th);
        h.ThoiHanHienThi = Cat(hienThi, 300);
        if (th == "") rs.Add("Sổ cũ không ghi thời hạn bảo quản.");
        else if (h.ThoiHanLoai == K.KHAC) rs.Add($"Thời hạn '{th}' không đọc được.");

        // Thời gian bắt đầu - kết thúc
        var bdO = d.O("thoi_gian");
        string nguyenVan;
        (Moc Bd, Moc Kt)? khoang;
        if (bdO is DateTime || ktRieng is DateTime)
        {
            var (bdChu, bd) = NgayTuO(bdO);
            var coKt = ktRieng is not (null or "");
            var (ktChu, kt) = coKt ? NgayTuO(ktRieng) : (bdChu, bd);
            nguyenVan = coKt ? $"{bdChu} - {ktChu}" : bdChu;
            khoang = bd is not null && kt is not null ? (bd, kt) : null;
        }
        else
        {
            nguyenVan = Chu(bdO);
            khoang = nguyenVan != "" ? DocKhoang(nguyenVan) : null;
        }
        h.SoCuThoiGian = Cat(nguyenVan, 200);

        var (nktChu, nkt) = NgayTuO(d.O("ngay_ket_thuc"));
        h.SoCuNgayKetThuc = Cat(nktChu, 100);
        var ketThuc = nkt ?? khoang?.Kt;
        if (nkt is not null && khoang is { } kh && nkt.Nam != kh.Kt.Nam)
        {
            // Không tự chọn một trong hai: năm kết thúc quyết định thời điểm hết hạn.
            rs.Add($"Năm ở cột 'Ngày công việc kết thúc' ({nkt.Nam}) khác năm kết thúc ở cột 'Ngày tháng BĐ - KT' ({kh.Kt.Nam}); chưa xác định năm kết thúc.");
            ketThuc = null;
        }
        else if (ketThuc is null) rs.Add("Không xác định được năm kết thúc (cần để tính thời hạn).");
        (h.ThoiGianKetThuc, h.NamKetThuc) = (ketThuc?.Chu ?? "", ketThuc?.Nam);
        var batDau = khoang?.Bd;
        if (batDau is not null && ketThuc is not null && batDau.Nam > ketThuc.Nam)
        {
            rs.Add("Thời gian bắt đầu sau năm kết thúc.");
            batDau = null;
        }
        h.ThoiGianBatDau = batDau?.Chu ?? "";

        // Số tờ
        var soTo = d.Chu("so_to");
        (h.SoToTrang, var lamSach) = DocSoTo(d.O("so_to"));
        if (lamSach) rs.Add($"Số tờ ghi '{soTo}', đã đọc là {h.SoToTrang}.");
        if (h.SoToTrang is null) rs.Add(soTo != "" ? $"Số tờ '{soTo}' không đọc được." : "Sổ cũ không ghi số tờ.");

        // Ngày nhập kho
        var (nnChu, nn) = NgayTuO(d.O("ngay_nhap"));
        h.SoCuNgayNhap = nn is { Chu.Length: 10 } ? DateOnly.ParseExact(nn.Chu, "dd/MM/yyyy", CultureInfo.InvariantCulture) : null;
        if (nnChu != "" && h.SoCuNgayNhap is null) rs.Add($"Ngày nhập '{nnChu}' không đọc được.");

        h.SoCuViTri = Cat(string.Join("; ", new[] { ("hop", "Hộp/cặp"), ("ho_so_so", "Hồ sơ số"), ("gia", "Giá") }.Where(z => d.Chu(z.Item1) != "").Select(z => $"{z.Item2}: {d.Chu(z.Item1)}")), 200);
        return (h, rs, gn);
    }
}
