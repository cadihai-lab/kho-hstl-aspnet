using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;
using KT = KhoHstl.NghiepVu.KhaiThac;
using NL = KhoHstl.DuLieu.DotNopLuu.CacTrangThai;
using PT = KhoHstl.DuLieu.PhieuYeuCau.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>Nội dung hướng dẫn và màn hình thực hành mô phỏng (tệp trong thư mục NoiDung).</summary>
public static class NoiDung
{
    private static Dictionary<string, object?> Muc(object? o) => (Dictionary<string, object?>)o!;
    private static object? Doc(string ten) => ChuanHoaJson.Doc(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "NoiDung", ten)));
    private static readonly Lazy<List<Dictionary<string, object?>>> _huongDan = new(() => [.. ((System.Collections.IEnumerable)Doc("huong_dan.json")!).Cast<object?>().Select(Muc)]);
    private static readonly Lazy<Dictionary<string, object?>> _thucHanh = new(() => Muc(Doc("thuc_hanh.json")));
    public static List<Dictionary<string, object?>> HuongDan => _huongDan.Value;
    public static Dictionary<string, object?> ThucHanh => _thucHanh.Value;
}

/// <summary>Số liệu và việc cần xử lý trong phạm vi người dùng; trang Tổng quan và Trợ lý lưu trữ dùng chung.</summary>
public abstract class TrangTongQuanChung : TrangHoSoChung
{
    protected sealed record The(string Ten, int So, string Url, string Kieu, string Bt, string Phu);
    protected sealed record Viec(string Ten, int So, string Url, string Muc = "thuong");
    protected const string DANG_CHO_DUNG = "Tài liệu đang cho sử dụng";

    protected (List<The> The, List<Viec> Viec) ChiSo()
    {
        var (the, viec, ds, nopLuu) = (new List<The>(), new List<Viec>(), Url_("ho_so_ds"), Url_("dot_nop_luu_ds"));
        if (Db.CoTheXem(Nd))
        {
            var d = Db.HoSoTrongPhamVi(Nd).GroupBy(h => 1).Select(g => new { TrongKho = g.Count(h => h.TrangThai == HS.TRONG_KHO), Chua = g.Count(h => h.TrangThai == HS.DA_NOP_LUU), ChoHuy = g.Count(h => h.TrangThai == HS.CHO_HUY), RaSoat = g.Count(h => h.CanRaSoat != "") }).FirstOrDefault();
            var chua = d?.Chua ?? 0;
            the =
            [
                new("Hồ sơ đang quản lý", (d?.TrongKho + d?.ChoHuy ?? 0) + chua, ds, "chinh", "ho-so", "Tổng hồ sơ"), new("Trong kho", d?.TrongKho ?? 0, $"{ds}?trang_thai={HS.TRONG_KHO}", "xanh", "kho", "Đã xếp lên kệ"),
                new("Đã nộp lưu, chưa vào kho", chua, $"{ds}?trang_thai={HS.DA_NOP_LUU}", "vang", "nhap-kho", "Chờ xếp vào kho"), new("Cần rà soát", d?.RaSoat ?? 0, $"{ds}?ra_soat=1", "xam", "kiem-ke", "Thiếu thông tin"),
            ];
            foreach (var (quyen, tt, ten) in new[] { (QH.TIEP_NHAN, NL.CHO_TIEP_NHAN, "Đợt nộp lưu chờ lưu trữ nhập"), (QH.KIEM_SOAT, NL.CHO_KIEM_SOAT, "Đợt nộp lưu chờ kiểm soát"), (QH.DUYET, NL.CHO_PHE_DUYET, "Đợt nộp lưu chờ phê duyệt") })
                if (CoQuyen(quyen)) viec.Add(new(ten, Db.DotTrongPhamVi(Nd).ConHoSo().Count(x => x.TrangThai == tt), $"{nopLuu}?trang_thai={tt}"));
            if (CoQuyen(QH.DUYET_XOA))
            {
                var hs = Db.HoSoTrongPhamVi(Nd);
                viec.Add(new("Đề xuất xóa hồ sơ chờ duyệt", Db.DeXuatXoa.Count(x => x.TrangThai == DeXuatXoa.CacTrangThai.CHO_DUYET && hs.Any(h => h.Id == x.HoSoId)), Url_("de_xuat_xoa_ds")));
            }
            if (CoQuyen(QH.TIEP_NHAN) || CoQuyen(QH.NHAP_KHO)) viec.Add(new("Hồ sơ đã nộp lưu, chưa xếp vào kho", chua, $"{ds}?trang_thai={HS.DA_NOP_LUU}"));
        }
        if (KT.LapDuoc(Db, Nd) || KT.XemTatCa(Db, Nd))
        {
            var phieu = Db.PhieuTrongPhamVi(Nd);
            var dem = phieu.GroupBy(p => p.TrangThai).Select(g => new { g.Key, So = g.Count() }).ToDictionary(x => x.Key, x => x.So);
            var (quaHan, url) = (phieu.QuaHan().Count(), Url_("phieu_ds"));
            void Phieu(string ten, string tt, string? quyen) { if (quyen is null || CoQuyen(quyen)) viec.Add(new(ten, dem.GetValueOrDefault(tt), $"{url}?loc={tt}")); }
            Phieu("Phiếu yêu cầu chờ kiểm tra", PT.CHO_KIEM_TRA, QK.GIAO_NHAN);
            Phieu("Phiếu yêu cầu chờ duyệt", PT.CHO_DUYET, QK.DUYET);
            Phieu("Phiếu đã duyệt, chờ giao tài liệu", PT.DA_DUYET, QK.GIAO_NHAN);
            Phieu(DANG_CHO_DUNG, PT.DANG_SU_DUNG, null);
            viec.Add(new("Phiếu quá hạn trả", quaHan, $"{url}?loc=qua_han", quaHan > 0 ? "nguy" : "thuong"));
        }
        // Theo tư cách thành viên của từng đợt, không theo vai trò; không là thành viên thì không hiện dòng này.
        if (Db.ThanhVienHoiDong.ThamGia(Nd.Id).Count(t => t.Dot.TrangThai == DotXetHuy.CacTrangThai.HOI_DONG && t.GuiLuc == null) is > 0 and var cho)
            viec.Add(new("Danh mục xét hủy chờ ý kiến của bạn (thành viên Hội đồng)", cho, Url_("hoi_dong_xet_huy_ds")));
        return (the, viec);
    }
}

/// <summary>
/// Trang đầu sau khi đăng nhập, trang chung của mạng nội bộ, hướng dẫn. Mọi con số đều lấy trong phạm vi người dùng được xem, dùng lại đúng
/// các hàm lọc phạm vi của từng phân hệ, nên trang Tổng quan không cho thấy nhiều hơn những gì mở được ở danh sách tương ứng.
/// </summary>
public sealed class TongQuanTrang : TrangTongQuanChung
{

    /// <summary>Chưa đăng nhập: trong mạng nội bộ thì trang chung (việc ai cũng làm được, người dùng yêu cầu 05/12/2026); ngoài thì về trang đăng nhập.</summary>
    [Trang("trang_chu", Khach = true)]
    public IActionResult TrangChu()
    {
        if (NdHoacKhach is null)
            return MangNoiBo.Co(Db.NguCanh.Ip)
                ? Ve("trang_chung.html", new() { ["kich_ban_cong_khai"] = new[] { "cong_khai_phieu", "cong_khai_lap_ho_so" }.ToDictionary(m => m, m => NoiDung.ThucHanh[m]) })
                : Yc.VeDangNhap();
        var (the, viec) = ChiSo();
        return Ve("trang_chu.html", new() { ["phan_cong"] = Db.PhanCongHieuLuc(Nd), ["the_so"] = the, ["viec"] = viec, ["so_viec"] = viec.Count(v => v.So > 0 && v.Ten != DANG_CHO_DUNG), ["bd"] = BieuDoHoSo() });
    }

    /// <summary>Hồ sơ đang quản lý theo đơn vị, theo năm kết thúc, cơ cấu thời hạn; null nếu không xem được hồ sơ nào.</summary>
    private Tui? BieuDoHoSo()
    {
        if (!Db.CoTheXem(Nd)) return null;
        var q = Db.HoSoTrongPhamVi(Nd).DangQuanLy();
        string Lk(params (string, object?)[] loc) => $"{Url_("ho_so_ds")}?{ThamSo.Noi(loc.Prepend(("trang_thai", LocHoSo.DANG_QUAN_LY)))}";
        var theoDv = q.GroupBy(h => new { h.DonViId, h.DonVi.Ten }).Select(g => new { g.Key.DonViId, g.Key.Ten, So = g.Count() }).OrderByDescending(d => d.So).ThenBy(d => d.Ten).Take(8).ToList()
            .ConvertAll(d => new BieuDo.Muc(d.Ten, d.So, Lk(("don_vi", d.DonViId), ("chi_don_vi", 1)), "Xem hồ sơ của đơn vị"));
        var theoNam = q.Where(h => h.NamKetThuc != null).GroupBy(h => h.NamKetThuc!.Value).Select(g => new { Nam = g.Key, So = g.Count() }).OrderByDescending(d => d.Nam).Take(20).ToList()
            .ConvertAll(d => new BieuDo.Muc(d.Nam, d.So, Lk(("nam_tu", d.Nam), ("nam_den", d.Nam))));
        theoNam.Reverse();
        var th = q.GroupBy(h => 1).Select(g => new { Vv = g.Count(h => h.ThoiHanLoai == "VINH_VIEN"), Sn = g.Count(h => h.ThoiHanLoai == "SO_NAM"), Tong = g.Count() }).FirstOrDefault();
        var (phan, tong) = BieuDo.CoCauThoiHan(th?.Vv ?? 0, th?.Sn ?? 0, th?.Tong - th?.Vv - th?.Sn ?? 0, m => Lk(("thoi_han", m)));
        return new() { ["theo_dv"] = theoDv, ["toi_da_dv"] = theoDv.LonNhat(), ["theo_nam"] = theoNam, ["toi_da_nam"] = theoNam.LonNhat(), ["thoi_han"] = phan, ["tong"] = tong };
    }

    private bool KhachNgoaiMang => NdHoacKhach is null && !MangNoiBo.Co(Db.NguCanh.Ip);

    /// <summary>Nội dung cho nút "Hướng dẫn". Chỉ là chữ, không có số liệu hồ sơ nên người chưa đăng nhập trong mạng nội bộ cũng đọc được.</summary>
    [Trang("huong_dan_du_lieu", Khach = true)]
    public IActionResult HuongDan()
    {
        if (KhachNgoaiMang) return Json_(new Tui { ["loi"] = "Cần đăng nhập" }, 403);
        var cuaBan = Db.PhanCongHieuLuc(NdHoacKhach).Select(p => p.VaiTro.Ma).ToHashSet();
        var ds = new List<Tui>();
        foreach (var g in NoiDung.HuongDan)
        {
            if (NdHoacKhach is null && g["can_dang_nhap"] is true) continue;
            var ma = (string)g["ma"]!;
            var m = new Tui(g) { ["thuc_hanh_that"] = NdHoacKhach is not null && TinhHuong.DS.ContainsKey(ma) ? Url_("thuc_hanh_bat_dau", ma) : "", ["cua_ban"] = ((System.Collections.IEnumerable)g["vai_tro"]!).Cast<string>().Any(cuaBan.Contains) };
            m.Remove("vai_tro");
            ds.Add(m);
        }
        return Json_(new Tui { ["ds"] = ds.OrderBy(m => m["cua_ban"] is not true).ToList() });
    }

    /// <summary>Trang thực hành mô phỏng: chữ hướng dẫn và màn hình giả, không đọc hay ghi dữ liệu hồ sơ.</summary>
    [Trang("thuc_hanh", Khach = true)]
    public IActionResult ThucHanh([FromRoute] string ma)
    {
        if (KhachNgoaiMang) return Json_(new Tui { ["loi"] = "Cần đăng nhập" }, 403);
        if (!NoiDung.ThucHanh.TryGetValue(ma, out var kb)) throw new KhongTimThay();
        return Ve("thuc_hanh.html", new() { ["kich_ban"] = kb, ["ma"] = ma, ["ten"] = NoiDung.HuongDan.Find(g => g["ma"] as string == ma)?["ten"] ?? ((Dictionary<string, object?>)kb!)["ten"] });
    }
}
