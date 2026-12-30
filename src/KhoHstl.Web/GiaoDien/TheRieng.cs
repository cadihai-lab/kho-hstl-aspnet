using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using KhoHstl.Web;

namespace KhoHstl.GiaoDien;

/// <summary>Thẻ và bộ lọc riêng của ứng dụng (không chứa nghiệp vụ).</summary>
public static partial class TheRieng
{
    /// <summary>Màu nhãn trạng thái: xanh = đã ổn định, vàng = đang chờ, xanh dương = đang diễn ra, đỏ = cần chú ý, còn lại xám.</summary>
    private static readonly Dictionary<string, string> Mau = new()
    {
        ["TRONG_KHO"] = "tt-xanh", ["HOAN_TAT"] = "tt-xanh", ["DA_NHAP_KHO"] = "tt-xanh", ["DA_TIEP_NHAN"] = "tt-xanh",
        ["CHO_TIEP_NHAN"] = "tt-vang", ["CHO_KIEM_SOAT"] = "tt-vang", ["CHO_PHE_DUYET"] = "tt-vang", ["DA_NOP_LUU"] = "tt-vang",
        ["CHO_KIEM_TRA"] = "tt-vang", ["CHO_DUYET"] = "tt-vang", ["TRA_LAI"] = "tt-vang",
        ["DA_DUYET"] = "tt-xanh-duong", ["DANG_SU_DUNG"] = "tt-xanh-duong", ["CHO_HUY"] = "tt-do", ["TU_CHOI"] = "tt-do",
    };

    /// <summary>Nhãn ngắn trong bảng danh sách; nhãn đầy đủ vẫn hiện khi rê chuột và ở trang chi tiết.</summary>
    private static readonly Dictionary<string, string> NhanNganHoSo = new()
    {
        ["NHAP"] = "Đang lập", ["CHO_TIEP_NHAN"] = "Chờ tiếp nhận", ["DA_NOP_LUU"] = "Chưa vào kho", ["TRONG_KHO"] = "Trong kho",
        ["CHO_HUY"] = "Chờ tiêu hủy", ["DA_HUY"] = "Đã tiêu hủy", ["DA_CHUYEN_DI"] = "Đã chuyển đi", ["HUY_NHAP"] = "Đã xóa",
    };

    public static BoDungTrang DangKy(BoDungTrang bo)
    {
        bo.TaoDuongDan = DuongDan.Tao;
        bo.BoLoc["lop_trang_thai"] = (v, _) => Mau.GetValueOrDefault(GiaTri.Chu(v), "");
        bo.BoLoc["nhan_ngan_ho_so"] = (v, _) => NhanNganHoSo.GetValueOrDefault(GiaTri.Chu(v)) ?? v;
        bo.BoLoc["ty_le"] = (v, t) => TyLe(v, t);
        bo.BoLoc["so"] = (v, _) => v is int or long ? Convert.ToInt64(v).ToString("#,0", SoViet) : v;
        bo.BoLoc["to_dam"] = (v, t) => TimKiem.ToDam(GiaTri.Dung(v) ? GiaTri.Chu(v) : "", GiaTri.DuyetQua(t).Select(GiaTri.Chu));
        bo.The["cac_cap_noi_dat"] = CacCapNoiDat;
        bo.The["nut_xoa"] = NutXoa;
        bo.The["nghe_duoc"] = (_, _) => TroLy.Giong.SanSang();
        return bo;
    }

    private static readonly System.Globalization.NumberFormatInfo SoViet = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = "," };

    private static double SoThuc(object? v) => v switch { null or "" => 0, int or long or double or decimal => Convert.ToDouble(v), _ => double.TryParse(GiaTri.Chu(v), System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0 };

    private static object TyLe(object? v, object? toiDa)
    {
        var (a, b) = (SoThuc(v), SoThuc(toiDa));
        return b <= 0 ? 0 : (int)Math.Clamp(Math.Round(a * 100 / b, MidpointRounding.ToEven), 0, 100);
    }

    // ---- Nơi đặt hồ sơ, ghi rõ từng cấp (Kho / Tầng nhà / Dãy / Kệ / Tầng kệ) ----
    // Tên vị trí do người dùng nhập ("Dãy kệ 12", "Kệ 02 - D12"); ở đây chỉ bỏ phần " - D12" thừa và chữ đầu trùng tên cấp.
    private static readonly Dictionary<string, (string Nhan, Regex Mau)> TienTo = new()
    {
        ["KHO"] = ("Kho", CapKho()), ["GIA"] = ("Dãy", CapGia()), ["KE"] = ("Kệ", CapKe()), ["NGAN"] = ("Tầng kệ", CapNgan()),
    };
    [GeneratedRegex(@"^kho\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex CapKho();
    [GeneratedRegex(@"^(?:dãy\s+kệ|dãy|giá)\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex CapGia();
    [GeneratedRegex(@"^kệ\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex CapKe();
    [GeneratedRegex(@"^(?:tầng\s+kệ|tầng|ngăn)\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex CapNgan();
    [GeneratedRegex(@"^(tầng\s+nhà|phòng)\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex CapPhong();

    private static (string, string) CapViTri(string loai, string ten)
    {
        var ngan = ten.Split(" - ")[0].Trim() is { Length: > 0 } n ? n : ten;
        if (loai == ViTri.CacLoai.PHONG)
            return CapPhong().Match(ngan) is { Success: true } p
                ? (p.Groups[1].Value.StartsWith("tầng", StringComparison.InvariantCultureIgnoreCase) ? "Tầng nhà" : "Phòng", p.Groups[2].Value) : ("Phòng", ngan);
        if (!TienTo.TryGetValue(loai, out var t)) return ("", ngan);
        return (t.Nhan, t.Mau.Match(ngan) is { Success: true } m ? m.Groups[1].Value : ngan);
    }

    private static KhoDb Db(NguCanhMau c) => ((YeuCau)c.BoNho["yeu_cau"]!).Db;

    /// <summary>[(tên cấp, giá trị)] từ Kho xuống vị trí. Cả cây vị trí đọc một lần cho mỗi trang (vài trăm dòng).</summary>
    private static object? CacCapNoiDat(NguCanhMau c, object?[] ts)
    {
        var ra = new List<(string, string)>();
        if (ts[0] is not ViTri vt) return ra;
        if (!c.BoNho.TryGetValue("cay_vi_tri", out var o))
            c.BoNho["cay_vi_tri"] = o = Db(c).ViTri.Select(v => new { v.Id, v.ViTriChaId, v.Loai, v.Ten }).ToDictionary(v => v.Id, v => (v.ViTriChaId, v.Loai, v.Ten));
        var cay = (Dictionary<long, (long? Cha, string Loai, string Ten)>)o!;
        var daQua = new HashSet<long>();
        for (long? n = vt.Id; n is { } i && cay.TryGetValue(i, out var v) && daQua.Add(i); n = v.Cha) ra.Add(CapViTri(v.Loai, v.Ten));
        ra.Reverse();
        return ra;
    }

    /// <summary>Nút Xóa: hiện với bản nháp (người có quyền lập) hoặc với quản trị được xóa tất cả. Không được phép thì để trống.</summary>
    private static object? NutXoa(NguCanhMau c, object?[] ts)
    {
        var yc = (YeuCau)c.BoNho["yeu_cau"]!;
        if (ts[0] is not IThucThe o || XoaDuLieu.MaLoai(o) is not { } ma || XoaDuLieu.DaXoa(o) || !XoaDuLieu.DuocXoa(yc.Db, yc.NguoiDung, XoaDuLieu.LOAI[ma], o)) return "";
        var (ve, lop) = (ts.Length > 1 ? GiaTri.Chu(ts[1]) : "", ts.Length > 2 ? GiaTri.Chu(ts[2]) : "");
        var duoi = ThamSo.Noi(new (string, object?)[] { ("id", XoaDuLieu.Id(o)), ("ve", ve) }.Where(x => x.Item2 is not ""));
        return new AnToan($"<a class=\"btn btn-sm btn-outline-danger {GiaTri.Thoat(lop)}\" href=\"{DuongDan.Tao("xoa_xac_nhan", ma)}?{GiaTri.Thoat(duoi)}\">Xóa</a>");
    }
}
