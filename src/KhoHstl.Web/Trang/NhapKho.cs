using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HV = KhoHstl.NghiepVu.HoSoDichVu;
using TK = KhoHstl.DuLieu.DotNhapKho.CacTrangThai;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>Đợt bàn giao nhập kho (mẫu M06, M07) và sổ M10.</summary>
public sealed class NhapKhoTrang : TrangHoSoChung
{
    // Quản trị xem để xóa, không lập, không xác nhận nhập kho.
    private IActionResult? KiemNhapKho() => KiemDangNhap() ?? (new[] { QH.TIEP_NHAN, QH.NHAP_KHO, "he_thong.xoa_tat_ca" }.Any(CoQuyen) ? null : TuChoi("Thiếu quyền nhập kho"));
    private List<NguoiDung> NguoiNhapKho() => Db.NguoiDung.Where(u => u.IsActive).ThuTuMacDinh().ToList().FindAll(u => Db.CoQuyen(u, QH.NHAP_KHO));
    private RedirectResult VeDot(long pk) => Chuyen("nhap_kho_chi_tiet", pk);
    private static IOrderedQueryable<HoSo> Xep(IQueryable<HoSo> q) => q.OrderBy(h => h.PhongId == null ? 1 : 0).ThenBy(h => h.Phong!.So).ThenBy(h => h.HoSoSo == null ? 1 : 0).ThenBy(h => h.HoSoSo).ThenBy(h => h.Id);
    private DotNhapKho LayDot(long pk) => Lay(Db.DotNhapKho.Include(d => d.NguoiBanGiao).Include(d => d.NguoiNhan).Where(d => d.Id == pk));

    [Trang("nhap_kho_ds", Khach = true)]
    public IActionResult Ds()
    {
        if (KiemNhapKho() is { } r) return r;
        // Không đếm hồ sơ đã hủy hoặc đã xóa; đợt đã nhập kho mà không còn hồ sơ nào thì bỏ khỏi danh sách.
        var q = Db.DotNhapKho.Include(d => d.NguoiBanGiao).Include(d => d.NguoiNhan).Where(d => d.TrangThai == TK.NHAP || d.DsHoSo.Any(h => h.TrangThai != TT.HUY_NHAP));
        var ky = ThamSo.KhoangNgay(Get.Lay("tu"), Get.Lay("den"));
        if (ky is { } k) { var (a, b) = ThamSo.ThoiDiem(k); q = q.Where(d => d.ThoiDiemNhapKho >= a && d.ThoiDiemNhapKho < b); }
        var dv = LocDonVi;
        if (dv is { } id) { var ids = DonVi.DsIdLocTheoId(Db, id); q = q.Where(d => d.DsHoSo.Any(h => ids.Contains(h.DonViId))); }
        var dem = Db.HoSo.Where(h => h.DotNhapKhoId != null && h.TrangThai != TT.HUY_NHAP).GroupBy(h => h.DotNhapKhoId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var ds = q.ThuTuMacDinh().ToList();
        foreach (var d in ds) d.SoHoSo = dem.GetValueOrDefault(d.Id);
        return Ve("ho_so/nhap_kho_ds.html", new() { ["ds"] = ds, ["ky"] = ky, ["loc_dv"] = dv });
    }

    /// <summary>?tu_dot=&lt;đợt nộp lưu&gt;: lập đợt nhập kho và đưa sẵn các hồ sơ đã tiếp nhận của đợt đó (chưa nhập kho).</summary>
    [Trang("nhap_kho_them"), Quyen(QH.TIEP_NHAN)]
    public IActionResult Them()
    {
        var form = new BieuDotNhapKho(Db, Gui, new DotNhapKho { NguoiBanGiaoId = Nd.Id }, NguoiNhapKho());
        var tuDot = ThamSo.So(Get.Lay("tu_dot"));
        var ds = tuDot is { } t ? Db.HoSo.Where(h => h.DotNopLuuId == t && h.TrangThai == TT.DA_NOP_LUU && h.DotNhapKhoId == null).Select(h => h.Id).ToList() : [];
        if (!form.HopLe()) return Ve("ho_so/form.html", new() { ["form"] = form, ["tieu_de"] = "Lập đợt bàn giao nhập kho" + (ds.Count > 0 ? $" cho {ds.Count} hồ sơ của đợt nộp lưu số {tuDot}" : "") });
        Db.TronVen(() =>
        {
            form.Luu();
            if (ds.Count > 0) HV.ThemVaoDotNhapKho(Db, form.DoiTuong.Id, ds);
        });
        if (ds.Count > 0) BaoXong($"Đã đưa {ds.Count} hồ sơ của đợt nộp lưu số {tuDot} vào đợt nhập kho.");
        return VeDot(form.DoiTuong.Id);
    }

    [Trang("nhap_kho_chi_tiet", Khach = true)]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        if (KiemNhapKho() is { } r) return r;
        var dot = LayDot(pk);
        var dangLap = dot.TrangThai == TK.NHAP;
        var sua = dangLap && CoQuyen(QH.TIEP_NHAN);
        if (LaGui && sua)
        {
            if (Post.Co("them")) Thu(() => HV.ThemVaoDotNhapKho(Db, pk, KhoTrang.DsId(Post, int.MaxValue, "ho_so")));
            else if (Post.Co("bo"))
            {
                var id = ThamSo.So(Post.Lay("bo")) ?? throw new KhongTimThay();
                Lay<HoSo>(id);
                Thu(() => HV.BoKhoiDotNhapKho(Db, pk, id));
            }
            return VeDot(pk);
        }
        return Ve("ho_so/nhap_kho_chi_tiet.html", new()
        {
            ["dot"] = dot, ["ds"] = Xep(Db.HoSo.Where(h => h.DotNhapKhoId == pk).Include(h => h.DonVi).Include(h => h.Phong).Include(h => h.Hop!.ViTri).Include(h => h.ViTri)).ToList(),
            ["sua"] = sua, ["cho"] = sua ? Xep(Db.HoSo.Where(h => h.TrangThai == TT.DA_NOP_LUU && h.DotNhapKhoId == null).Include(h => h.DonVi).Include(h => h.Phong)).Take(500).ToList() : [],
            ["dang_lap"] = dangLap, ["ds_nguoi_nhan"] = sua ? NguoiNhapKho().FindAll(u => u.Id != dot.NguoiNhanId) : [],
            ["xac_nhan"] = dangLap && dot.NguoiNhanId == Nd.Id && CoQuyen(QH.NHAP_KHO), ["form_ban_quet"] = new BieuBanQuet(null),
        });
    }

    /// <summary>Đợt còn đang lập: người có quyền tiếp nhận đổi người quản lý kho nhận (tránh đợt bị treo khi người nhận nghỉ).</summary>
    [Trang("nhap_kho_doi_nguoi_nhan", Khach = true, ChiGui = true)]
    public IActionResult DoiNguoiNhan([FromRoute] long pk)
    {
        if (KiemDangNhap() is { } r) return r;
        if (!CoQuyen(QH.TIEP_NHAN)) return TuChoi("Thiếu quyền tiếp nhận");
        Lay<DotNhapKho>(pk);
        var moi = ThamSo.So(Post.Lay("nguoi_nhan")) is { } id ? NguoiNhapKho().Find(u => u.Id == id) : null;
        if (moi is null) BaoLoi("Chọn người có quyền nhập kho.");
        else Thu(() => HV.DoiNguoiNhan(Db, pk, Nd, moi), $"Đã đổi người nhận sang {(moi.HoTen != "" ? moi.HoTen : moi.Username)}.");
        return VeDot(pk);
    }

    [Trang("nhap_kho_xac_nhan"), Quyen(QH.NHAP_KHO)]
    public IActionResult XacNhan([FromRoute] long pk)
    {
        var dot = Lay<DotNhapKho>(pk);
        if (dot.NguoiNhanId != Nd.Id) return TuChoi("Chỉ người quản lý kho được ghi trong đợt mới xác nhận");
        var ds = Xep(Db.HoSo.Where(h => h.DotNhapKhoId == pk).Include(h => h.DonVi).Include(h => h.Phong)).ToList();
        var (hop, tang) = NoiDatChoPhep(Db, Nd);
        if (LaGui)
        {
            var (xep, loi) = (new Dictionary<long, IThucThe>(), new List<string>());
            foreach (var h in ds)
                try { if (QuanLyKho.TimNoiDat(Post.Lay($"noi_{h.Id}", ""), hop, tang) is { } noi) xep[h.Id] = noi; }
                catch (LoiNghiepVu e) { loi.AddRange(e.CacLoi); }
            if (Thu(() =>
            {
                if (loi.Count > 0) throw new LoiNghiepVu(loi.Distinct().Order(ThuTuPython.Chung).Take(10));
                HV.XacNhanNhapKho(Db, pk, Nd, xep);
            }, "Đã nhập kho. Nhãn M08 của các hộp/cặp/bìa đã cập nhật từ/đến hồ sơ số.")) return VeDot(pk);
        }
        return Ve("ho_so/nhap_kho_xac_nhan.html", new()
        {
            ["dot"] = dot, ["ds"] = ds, ["ds_hop"] = hop.Include(h => h.ViTri).OrderBy(h => h.Ma).ToList(), ["ds_tang"] = tang.OrderBy(v => v.Ma).ToList(), ["chon"] = LaGui ? ThamSo.Loc(Post) : new Tui(),
        });
    }

    [Trang("nhap_kho_ban_quet", Khach = true, ChiGui = true)]
    public IActionResult BanQuet([FromRoute] long pk)
    {
        if (KiemNhapKho() is { } r) return r;
        var dot = Lay<DotNhapKho>(pk);
        var form = new BieuBanQuet(Post);
        if (form.HopLe())
        {
            dot.BanQuet = TepLuu.Luu(form.Tep, "DotNhapKho.BanQuet");
            Db.SaveChanges();
            BaoXong("Đã lưu bản quét.");
        }
        else BaoLoi(string.Join(' ', form.MoiLoi));
        return VeDot(pk);
    }

    [Trang("nhap_kho_ban_quet_xem", Khach = true)]
    public IActionResult BanQuetXem([FromRoute] long pk) => KiemNhapKho() ?? XemPdf(Lay<DotNhapKho>(pk).BanQuet, $"nhap_kho_{pk}.pdf");

    [Trang("nhap_kho_in", Khach = true)]
    public IActionResult In([FromRoute] long pk, [FromRoute] string mau)
    {
        if (KiemNhapKho() is { } r) return r;
        var dot = LayDot(pk);
        if (mau is not ("m06" or "m07")) throw new KhongTimThay();
        var ds = Xep(Db.HoSo.Where(h => h.DotNhapKhoId == pk).Include(h => h.Phong).Include(h => h.DonVi)).ToList();
        var dv = ds.Select(h => h.DonVi).DistinctBy(d => d.Id).ToList();
        return Ve($"ho_so/in_{mau}.html", new()
        {
            ["dot"] = dot, ["ds"] = ds, ["tk"] = ThongKeMau.Tinh(ds), ["don_vi"] = dv.Select(d => d.Ten).Order(ThuTuPython.Chung).ToList(),
            ["ten_tren_mau"] = string.Join(", ", dv.Select(d => d.TenTrenMau).Distinct().Order(ThuTuPython.Chung)),
        });
    }

    [Trang("so_m10", Khach = true)]
    public IActionResult SoM10()
    {
        if (KiemNhapKho() is { } r) return r;
        var ds = Db.DotNhapKho.Where(d => d.TrangThai == TK.DA_NHAP_KHO).Include(d => d.NguoiBanGiao).OrderBy(d => d.ThoiDiemNhapKho == null ? 1 : 0).ThenBy(d => d.ThoiDiemNhapKho).ThenBy(d => d.Id).ToList();
        var hs = Db.HoSo.Where(h => h.DotNhapKho!.TrangThai == TK.DA_NHAP_KHO).GroupBy(h => new { Dot = h.DotNhapKhoId!.Value, h.DonVi.Ten }).Select(g => new { g.Key.Dot, g.Key.Ten, N = g.Count() }).ToList().ToLookup(x => x.Dot);
        foreach (var d in ds) d.SoHoSo = hs[d.Id].Sum(x => x.N);
        return Ve("ho_so/so_m10.html", new() { ["dong"] = ds.Select((d, i) => (i + 1, d, hs[d.Id].Select(x => x.Ten).Order(ThuTuPython.Chung).ToList())).ToList() });
    }
}
