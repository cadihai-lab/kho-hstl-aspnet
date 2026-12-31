using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;
using KQ = KhoHstl.DuLieu.DongKiemKe.CacKetQua;

namespace KhoHstl.NghiepVu;

/// <summary>Dựng số liệu cho các biểu đồ trên trang (mẫu _bieu_do_*.html). Không chứa nghiệp vụ.</summary>
public static class BieuDo
{
    /// <summary>Một thanh, cột; Url trống thì không bấm được.</summary>
    public sealed record Muc(object Nhan, long So, string Url = "", string GoiY = "");
    /// <summary>Một phần của vành khuyên: vòng cung SVG (chu vi 100, bắt đầu ở đỉnh 12 giờ, theo chiều kim đồng hồ).</summary>
    public sealed record Phan(string Nhan, long So, string Mau, double DoDai, double ConLai, double Lech, string Url);

    public static (List<Phan> Phan, long Tong) CoCauThoiHan(long vinhVien, long coThoiHan, long khac, Func<string, string> url)
    {
        var ds = new[] { ("Vĩnh viễn", vinhVien, "#AE1C3F", "VINH_VIEN"), ("Có thời hạn", coThoiHan, "#053E2B", "SO_NAM"), ("Chưa có hoặc khác", khac, "#C8CCD2", "KHAC") }.Where(x => x.Item2 > 0).ToList();
        var (tong, da, ra) = (ds.Sum(x => x.Item2), 0L, new List<Phan>());
        foreach (var (nhan, so, mau, ma) in ds)
        {
            var dau = Math.Round(da * 100.0 / tong, 2);
            da += so;
            var cuoi = Math.Round(da * 100.0 / tong, 2);
            ra.Add(new(nhan, so, mau, Math.Round(cuoi - dau, 2), Math.Round(100 - (cuoi - dau), 2), Math.Round(25 - dau, 2), url(ma)));
        }
        return (ra, tong);
    }

    public static long LonNhat(this IEnumerable<Muc> ds) => ds.Select(d => d.So).DefaultIfEmpty(0).Max();
}

/// <summary>Số liệu thống kê chung, lấy trực tiếp từ dữ liệu hệ thống (chỉ đọc). Chi nhánh dùng trang này làm báo cáo thống kê (02/12/2026);
/// nếu có mẫu báo cáo định kỳ bắt buộc thì ánh xạ số liệu dưới đây vào mẫu đó, không tự đặt chỉ tiêu mới.
/// Tham số dvs: tập id đơn vị được tính; null là toàn chi nhánh.</summary>
public static class ThongKe
{
    /// <summary>Một dòng đếm hồ sơ (theo đơn vị hoặc theo năm), cũng dùng cho dòng cộng.</summary>
    public sealed class Dem
    {
        public long? DonViId { get; init; }
        public string Ma { get; set; } = "";
        public string Ten { get; set; } = "";
        public int? NamKetThuc { get; init; }
        public int Tong { get; init; }
        public int VinhVien { get; init; }
        public int CoThoiHan { get; init; }
        public int Khac => Tong - VinhVien - CoThoiHan;
        public int Giay { get; init; }
        public int DienTu { get; init; }
        public int ChuaVaoKho { get; init; }
        public int ChoHuy { get; init; }
        public long SoTo { get; init; }

        public static Dem Cong(List<Dem> ds) => new()
        {
            Tong = ds.Sum(d => d.Tong), VinhVien = ds.Sum(d => d.VinhVien), CoThoiHan = ds.Sum(d => d.CoThoiHan), Giay = ds.Sum(d => d.Giay), DienTu = ds.Sum(d => d.DienTu),
            ChuaVaoKho = ds.Sum(d => d.ChuaVaoKho), ChoHuy = ds.Sum(d => d.ChoHuy), SoTo = ds.Sum(d => d.SoTo),
        };
    }

    /// <summary>Hồ sơ lưu trữ đang quản lý: đã nộp lưu (kể cả chưa vào kho) đến trước khi tiêu hủy hoặc chuyển đi.</summary>
    private static readonly string[] DANG_QUAN_LY = [HS.DA_NOP_LUU, HS.TRONG_KHO, HS.CHO_HUY];
    public static IQueryable<HoSo> DangQuanLy(this IQueryable<HoSo> q) => q.Where(h => DANG_QUAN_LY.Contains(h.TrangThai));
    private static IQueryable<HoSo> Thuoc(this IQueryable<HoSo> q, HashSet<long>? dvs) => dvs is null ? q : q.Where(h => dvs.Contains(h.DonViId));

    public static (List<Dem> Dong, Dem Tong) TheoDonVi(KhoDb db, HashSet<long>? dvs)
    {
        var dong = db.HoSo.DangQuanLy().Thuoc(dvs).GroupBy(h => h.DonViId).Select(g => new Dem
        {
            DonViId = g.Key, Tong = g.Count(), VinhVien = g.Count(h => h.ThoiHanLoai == "VINH_VIEN"), CoThoiHan = g.Count(h => h.ThoiHanLoai == "SO_NAM"),
            Giay = g.Count(h => h.HinhThuc == HoSo.CacHinhThuc.GIAY), DienTu = g.Count(h => h.HinhThuc == HoSo.CacHinhThuc.DIEN_TU), ChuaVaoKho = g.Count(h => h.TrangThai == HS.DA_NOP_LUU),
            ChoHuy = g.Count(h => h.TrangThai == HS.CHO_HUY), SoTo = g.Sum(h => (long?)h.SoToTrang) ?? 0,
        }).ToList();
        var dv = db.DonVi.Select(d => new { d.Id, d.Ma, d.Ten }).ToDictionary(d => d.Id);
        foreach (var d in dong) (d.Ma, d.Ten) = (dv[d.DonViId!.Value].Ma, dv[d.DonViId.Value].Ten);
        return ([.. dong.OrderBy(d => d.Ma, ThuTuPython.Chung)], Dem.Cong(dong));
    }

    public static (List<Dem> Dong, Dem Tong) TheoNam(KhoDb db, HashSet<long>? dvs)
    {
        var dong = db.HoSo.DangQuanLy().Thuoc(dvs).GroupBy(h => h.NamKetThuc)
            .Select(g => new Dem { NamKetThuc = g.Key, Tong = g.Count(), VinhVien = g.Count(h => h.ThoiHanLoai == "VINH_VIEN"), CoThoiHan = g.Count(h => h.ThoiHanLoai == "SO_NAM") }).ToList();
        return ([.. dong.OrderBy(d => d.NamKetThuc ?? int.MaxValue)], Dem.Cong(dong));
    }

    public sealed record DongKho(ViTri Kho, int SoHop, int? SucChua, int? TyLe, int SoHoSo);

    /// <summary>Mỗi kho (vị trí gốc): hộp đang dùng so với sức chứa khai báo ở cấp kho; số hồ sơ trong kho.</summary>
    public static List<DongKho> Kho(KhoDb db) =>
        db.ViTri.Where(v => v.ViTriChaId == null).OrderBy(v => v.Ma).ToList().ConvertAll(k =>
        {
            var ids = k.DsIdCaNhanh(db);
            var soHop = db.Hop.Count(h => ids.Contains(h.ViTriId) && h.ConSuDung);
            return new DongKho(k, soHop, k.SucChuaHop, k.SucChuaHop is > 0 and var sc ? (int)Math.Round(soHop * 100.0 / sc) : null,
                db.HoSo.DangOTrongKho().Count(h => h.HopId != null && ids.Contains(h.Hop!.ViTriId) || h.ViTriId != null && ids.Contains(h.ViTriId.Value)));
        });

    public sealed record DongKhaiThac(string HinhThuc, int SoPhieu, long SoLuong);
    public sealed record DongChuyen(string Loai, int SoDot, int SoHoSo);
    public sealed record Ky(int TiepNhan, int NhapKho, int DuLieuCu, List<DongKhaiThac> KhaiThac, int KhaiThacPhieu, int KhaiThacNgoai, int DotHuy, int DaHuy, int DotKiemKe, int KkThieu, int KkHuHong, int KkThua, List<DongChuyen> DieuChuyen);

    /// <summary>Hoạt động có ngày trong [tu, den] theo giờ địa phương; có giới hạn đơn vị thì mọi số liệu chỉ tính hồ sơ của các đơn vị đó.</summary>
    public static Ky TrongKy(KhoDb db, DateOnly tu, DateOnly den, HashSet<long>? dvs)
    {
        var (a, b) = Web.ThamSo.ThoiDiem((tu, den));
        var hs = db.HoSo.Thuoc(dvs);
        var giao = db.GiaoNhan.Where(g => g.ThoiGianGiao >= a && g.ThoiGianGiao < b);
        var dotHuy = db.DotXetHuy.Where(d => d.TrangThai == DotXetHuy.CacTrangThai.HOAN_TAT && d.HuyNgay >= tu && d.HuyNgay <= den);
        var dotKk = db.DotKiemKe.Where(d => d.TrangThai == DotKiemKe.CacTrangThai.HOAN_TAT && d.NgayKetThuc >= a && d.NgayKetThuc < b);
        var dotDc = db.DotDieuChuyen.Where(d => d.TrangThai == DotDieuChuyen.CacTrangThai.DA_DIEU_CHUYEN && d.ThoiDiemXacNhan >= a && d.ThoiDiemXacNhan < b);
        var daHuy = db.DongDanhMuc.Where(d => d.DaHuy && dotHuy.Any(x => x.Id == d.DotId));
        var dongKk = db.DongKiemKe.Where(d => dotKk.Any(x => x.Id == d.HopKiemKe.DotId));
        var dongDc = db.DongDieuChuyen.Where(d => d.ConTrongDot);
        if (dvs is not null)
        {
            giao = giao.Where(g => g.Phieu.DsHoSo.Any(h => dvs.Contains(h.DonViId)));
            daHuy = daHuy.Where(d => dvs.Contains(d.HoSo.DonViId));
            dongKk = dongKk.Where(d => dvs.Contains(d.HoSo!.DonViId));
            dongDc = dongDc.Where(d => dvs.Contains(d.DonViCuId));
            dotHuy = dotHuy.Where(d => d.DsDong.Any(x => dvs.Contains(x.HoSo!.DonViId)));
            dotKk = dotKk.Where(d => db.DongKiemKe.Any(x => x.HopKiemKe.DotId == d.Id && dvs.Contains(x.HoSo!.DonViId)));
            dotDc = dotDc.Where(d => db.DongDieuChuyen.Any(x => x.DotId == d.Id && dvs.Contains(x.DonViCuId)));
        }
        return new(
            hs.Count(h => h.DotNopLuu!.ThoiDiemTiepNhan >= a && h.DotNopLuu.ThoiDiemTiepNhan < b), hs.Count(h => h.DotNhapKho!.ThoiDiemNhapKho >= a && h.DotNhapKho.ThoiDiemNhapKho < b),
            hs.Count(h => h.Nguon == HoSo.CacNguon.DU_LIEU_CU && h.NgayTao >= a && h.NgayTao < b),
            [.. PhieuYeuCau.CacHinhThuc.TatCa.Select(x => new DongKhaiThac(x.Item2, giao.Count(g => g.Phieu.HinhThuc == x.Item1), giao.Where(g => g.Phieu.HinhThuc == x.Item1).Sum(g => (long?)g.SoLuong) ?? 0))],
            giao.Count(), giao.Count(g => g.Phieu.BenNgoai), dotHuy.Count(), daHuy.Count(), dotKk.Count(),
            dongKk.Count(d => d.KetQua == KQ.THIEU && !d.DangMuon), dongKk.Count(d => d.KetQua == KQ.HU_HONG), dongKk.Count(d => d.KetQua == KQ.THUA),
            [.. DotDieuChuyen.CacLoai.TatCa.Select(x => new DongChuyen(x.Item2, dotDc.Count(d => d.Loai == x.Item1), dongDc.Count(d => d.Dot.Loai == x.Item1 && dotDc.Any(y => y.Id == d.DotId))))]);
    }

    public sealed record HienTai(int HetHanChuaXet, int QuaHanTra);

    /// <summary>Số liệu tại thời điểm xem, không theo kỳ.</summary>
    public static HienTai LucNay(KhoDb db, HashSet<long>? dvs)
    {
        var dang = db.HoSo.DangXetHuy().Select(h => h.Id);
        var qh = db.PhieuYeuCau.QuaHan();
        if (dvs is not null) qh = qh.Where(p => p.DsHoSo.Any(h => dvs.Contains(h.DonViId)));
        return new(XetHuy.HetHan(db).Thuoc(dvs).Count(h => !dang.Contains(h.Id)), qh.Count());
    }
}
