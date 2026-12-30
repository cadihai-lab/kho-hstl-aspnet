using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.In;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using HV = KhoHstl.NghiepVu.HoSoDichVu;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;
using TX = KhoHstl.DuLieu.DeXuatXoa.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>Phần dùng chung của các trang hồ sơ, nộp lưu, nhập kho.</summary>
public abstract class TrangHoSoChung : TrangWeb
{
    /// <summary>Phòng lập hồ sơ in được nhãn QR cho hồ sơ của mình ngay khi lập danh sách nộp lưu (người dùng yêu cầu 05/12/2026).</summary>
    protected bool DuocInNhan => new[] { QH.TIEP_NHAN, QH.NHAP_KHO, "kho.quan_ly_hop", QH.LAP }.Any(CoQuyen);
    protected ContentResult? KiemXem() => Db.CoTheXem(Nd) ? null : TuChoi("Thiếu quyền xem hồ sơ");
    /// <summary>Trang cho cả khách vào, chưa đăng nhập thì về trang đăng nhập.</summary>
    protected IActionResult? KiemDangNhap() => NdHoacKhach is null ? Chuyen("dang_nhap") : null;

    protected long? LocDonVi => ThamSo.So(LayGet("don_vi"));

    protected static (IQueryable<Hop> Hop, IQueryable<ViTri> Tang) NoiDatChoPhep(KhoDb db, NguoiDung nd)
    {
        var pv = db.ViTriTrongPhamVi(nd, QH.NHAP_KHO);
        return (db.Hop.Where(h => h.ConSuDung && pv.Any(v => v.Id == h.ViTriId)),
                pv.Where(v => v.ConSuDung && v.Loai != ViTri.CacLoai.KHO && !v.DsViTriCon.Any(c => c.ConSuDung)));
    }

    /// <summary>Chạy một việc; lỗi nghiệp vụ thì báo lên trang kế tiếp.</summary>
    protected bool Thu(Action viec, string? xong = null)
    {
        try { viec(); }
        catch (LoiNghiepVu e) { BaoLoi(e.Message); return false; }
        if (xong is not null) BaoXong(xong);
        return true;
    }

    protected IActionResult XemPdf(string? tep, string ten) => TepLuu.Doc(tep) is { } nd ? MoXem(nd, "application/pdf", ten) : throw new KhongTimThay();
}

/// <summary>Bộ lọc tra cứu hồ sơ từ tham số trên đường dẫn.</summary>
public static class LocHoSo
{
    /// <summary>Nhóm "đang quản lý": cùng phạm vi với số liệu trên Tổng quan và Thống kê.</summary>
    public const string DANG_QUAN_LY = "DANG_QUAN_LY";
    public static readonly string[] TT_DANG_QUAN_LY = [TT.DA_NOP_LUU, TT.TRONG_KHO, TT.CHO_HUY];
    private static readonly string[] TEN = ["q", "trang_thai", "ra_soat", "don_vi", "chi_don_vi", "nam_tu", "nam_den", "thoi_han", "loai", "hop", "phong", "hinh_thuc", "nguon", "nhap_tu", "nhap_den",
        "huy_tu", "huy_den"];

    public static (IQueryable<HoSo> Q, Dictionary<string, string> V, PhanTich Pt) Ap(KhoDb db, IQueryable<HoSo> q, DuLieuGui g, HashSet<long>? phamVi)
    {
        var v = TEN.ToDictionary(k => k, k => g.Lay(k, "").Trim());
        if (v["q"].Length > 300) v["q"] = v["q"][..300];
        (q, var pt) = TimKiem.Loc(db, q, v["q"]); // mã, tiêu đề, ghi chú, mục lục văn bản, ngày, "cụm từ"
        var tt = v["trang_thai"];
        if (TT.TatCa.Co(tt)) q = q.Where(h => h.TrangThai == tt);
        else if (tt == DANG_QUAN_LY) q = q.Where(h => TT_DANG_QUAN_LY.Contains(h.TrangThai));
        if (v["ra_soat"] != "") q = q.Where(h => h.CanRaSoat != "");
        if (ThamSo.So(v["don_vi"]) is { } dv && (phamVi is null || phamVi.Contains(dv)))
        {
            // chi_don_vi=1: riêng đơn vị đó (liên kết từ biểu đồ đếm theo từng đơn vị), không gồm đơn vị bên dưới.
            var ids = v["chi_don_vi"] != "" ? [dv] : DonVi.DsIdLocTheoId(db, dv);
            q = q.Where(h => ids.Contains(h.DonViId));
        }
        if (ThamSo.So(v["nam_tu"]) is { } tu) q = q.Where(h => h.NamKetThuc >= tu);
        if (ThamSo.So(v["nam_den"]) is { } den) q = q.Where(h => h.NamKetThuc <= den);
        var th = v["thoi_han"];
        if (th is "VINH_VIEN" or "SO_NAM") q = q.Where(h => h.ThoiHanLoai == th);
        else if (th == "KHAC") q = q.Where(h => h.ThoiHanLoai != "VINH_VIEN" && h.ThoiHanLoai != "SO_NAM"); // khác hoặc chưa có thời hạn, đúng như phần xám của biểu đồ
        if (v["loai"] is { Length: > 0 } loai) q = q.Where(h => h.LoaiHoSo!.Ma == loai);
        if (v["hop"] is { Length: > 0 })
        {
            var ma = v["hop"].ToUpperInvariant();
            // Mã vị trí: mọi hồ sơ trong hộp/cặp/bìa hoặc để rời tại vị trí đó và cấp dưới.
            var ids = db.ViTri.ThuTuMacDinh().FirstOrDefault(x => x.Ma.ToUpper() == ma)?.DsIdCaNhanh(db) ?? [];
            q = q.Where(h => h.Hop!.Ma.ToUpper() == ma || ids.Contains(h.Hop.ViTriId) || h.ViTriId != null && ids.Contains(h.ViTriId.Value));
        }
        if (v["phong"] is { Length: > 0 }) { var p = v["phong"].ToUpperInvariant(); q = q.Where(h => h.Phong!.So.ToUpper() == p); }
        var (ht, ng) = (v["hinh_thuc"], v["nguon"]);
        if (HoSo.CacHinhThuc.TatCa.Co(ht)) q = q.Where(h => h.HinhThuc == ht);
        if (HoSo.CacNguon.TatCa.Co(ng)) q = q.Where(h => h.Nguon == ng);
        // Kỳ báo cáo (từ trang Thống kê): ngày đưa vào hệ thống, ngày hủy theo đợt xét hủy đã hoàn tất.
        if (ThamSo.KhoangNgay(v["nhap_tu"], v["nhap_den"]) is { } kn) { var (a, b) = ThamSo.ThoiDiem(kn); q = q.Where(h => h.NgayTao >= a && h.NgayTao < b); }
        if (ThamSo.KhoangNgay(v["huy_tu"], v["huy_den"]) is var (x, y))
            q = q.Where(h => h.DsDongXetHuy.Any(d => d.DaHuy && d.Dot.HuyNgay >= x && d.Dot.HuyNgay <= y && d.Dot.TrangThai == DotXetHuy.CacTrangThai.HOAN_TAT));
        return (q, v, pt);
    }
}

/// <summary>Danh sách, chi tiết, sửa hồ sơ; nhãn QR; phông; thời hạn; đề xuất xóa.</summary>
public sealed class HoSoTrang : TrangHoSoChung
{
    private static string GhepTham(IEnumerable<KeyValuePair<string, string>> v) => ThamSo.Noi(v.Where(x => x.Value != "").Select(x => (x.Key, (object?)x.Value)));

    [Trang("ho_so_ds")]
    public IActionResult Ds()
    {
        if (KiemXem() is { } r) return r;
        var pv = Db.PhamViXem(Nd);
        var goc = Db.HoSoTrongPhamVi(Nd).Include(h => h.DonVi).Include(h => h.Phong).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).Include(h => h.LoaiHoSo);
        // Gõ hoặc quét QR đúng nguyên mã hồ sơ (không kèm bộ lọc nào khác): khớp đúng một hồ sơ thì mở thẳng hồ sơ đó.
        var ma = LayGet("q");
        if (ma != "" && !ma.Contains(' ') && !Get.CacTen.Any(k => k is not ("q" or "qr") && Get.Lay(k, "") != ""))
        {
            var hoa = ma.ToUpperInvariant();
            if (goc.Where(h => h.Ma.ToUpper() == hoa).Select(h => h.Id).Take(2).ToList() is [var id]) return Chuyen("ho_so_chi_tiet", id);
        }
        var (q, v, pt) = LocHoSo.Ap(Db, goc, Get, pv);
        q = TimKiem.XepHang(Db, q, pt, v["q"]);
        var soLoc = new[] { "don_vi", "nam_tu", "nam_den", "thoi_han", "loai", "hop", "phong", "hinh_thuc", "nguon" }.Count(k => v[k] != "");
        var trang = new TrangDs<HoSo>(q, 50, Get.Lay("trang"));
        TimKiem.GanVanBanKhop(Db, trang.ObjectList, pt.Chu);
        return Ve("ho_so/ho_so_ds.html", new()
        {
            ["in_nhan"] = DuocInNhan,
            ["tu_khoa"] = pt.CacChu,
            ["nhan_tim"] = pt.Nhan().Select(n => (n.Nhan, GhepTham(v.Select(x => x.Key == "q" ? new(x.Key, n.ConLai) : x)))).ToList(),
            ["trang"] = trang, ["v"] = new Tui(v.ToDictionary(x => x.Key, x => (object?)x.Value)), ["nang_cao"] = soLoc > 0, ["so_loc_them"] = soLoc,
            ["ds_trang_thai"] = TT.TatCa.Where(c => c.Ma != TT.HUY_NHAP).Prepend((LocHoSo.DANG_QUAN_LY, "Đang quản lý (đã nộp lưu, trong kho, chờ hủy)")).ToList(),
            ["ds_don_vi"] = Db.DonVi.Where(d => pv == null || pv.Contains(d.Id)).OrderBy(d => d.Ma).ToList(),
            ["ds_thoi_han"] = new List<(string, string)> { ("VINH_VIEN", "Vĩnh viễn"), ("SO_NAM", "Có thời hạn (số năm)"), ("KHAC", "Khác / chưa có") },
            ["ky_nhap"] = ThamSo.KhoangNgay(v["nhap_tu"], v["nhap_den"]), ["ky_huy"] = ThamSo.KhoangNgay(v["huy_tu"], v["huy_den"]),
            ["ds_hinh_thuc"] = HoSo.CacHinhThuc.TatCa, ["ds_nguon"] = HoSo.CacNguon.TatCa, ["tham_so"] = GhepTham(v), ["sua_thoi_han"] = CoQuyen(QH.TIEP_NHAN),
        });
    }

    /// <summary>Hồ sơ cần in nhãn, gáy: theo vi_tri=… (mọi hồ sơ đang ở đó) hoặc các id=… đã chọn.</summary>
    private (List<HoSo> Ds, ViTri? ViTri) ChonHoSo()
    {
        var q = Db.HoSoTrongPhamVi(Nd).Include(h => h.DonVi).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).AsQueryable();
        ViTri? vt = null;
        if (ThamSo.So(Get.Lay("vi_tri")) is { } vtId)
        {
            vt = Lay<ViTri>(vtId);
            var ids = vt.DsIdCaNhanh(Db);
            q = q.DangOTrongKho().Where(h => h.ViTriId != null && ids.Contains(h.ViTriId.Value) || ids.Contains(h.Hop!.ViTriId));
        }
        else { var ids = KhoTrang.DsId(Get, 600); q = q.Where(h => ids.Contains(h.Id)); }
        return (q.OrderBy(h => h.Ma).ThenBy(h => h.Id).Take(1000).ToList(), vt);
    }

    /// <summary>Gáy dán hồ sơ có mã QR, tải về tệp Word (người dùng yêu cầu 30/12/2026).</summary>
    [Trang("ho_so_gay")]
    public IActionResult InGay()
    {
        if (KiemXem() is { } r) return r;
        if (!DuocInNhan) return TuChoi("Thiếu quyền in nhãn hồ sơ");
        var (ds, vt) = ChonHoSo();
        var nhan = ds.Where(h => h.Ma != "").Select(h => new Gay.Nhan(h.Ma, "", h.Ma, h.SoTapHienThi is { Length: > 0 } t ? $"{h.TieuDe} ({t})" : h.TieuDe,
        [
            .. new[]
            {
                h.NamKetThuc is { } n ? $"Năm {n}" : "", h.DonVi.Ten, h.CanRaSoat != "" || h.ThoiHanHienThi == "" ? "" : $"Thời hạn: {h.ThoiHanHienThi}", h.MaNoiDat != "" ? $"Nơi đặt: {h.MaNoiDat}" : "",
            }.Where(x => x != ""),
        ])).ToList();
        return TrangGay(Gay.HO_SO, nhan, ds.Select(h => h.Id), vt?.Id, "ho_so.HoSo", ds.Count - nhan.Count);
    }

    /// <summary>Nhãn QR dán trên từng hồ sơ (nội bộ, không phải mẫu của QT 2719). QR chỉ chứa mã hồ sơ (ký hiệu thông tin). Chọn hồ sơ bằng
    /// ?id=... (nhiều lần) hoặc ?vi_tri=&lt;id&gt; (mọi hồ sơ đang trong kho tại vị trí đó và cấp dưới). Chỉ in được hồ sơ trong phạm vi được xem.</summary>
    [Trang("ho_so_nhan_qr")]
    public IActionResult NhanQr()
    {
        if (KiemXem() is { } r) return r;
        if (!DuocInNhan) return TuChoi("Thiếu quyền in nhãn hồ sơ");
        var (ds, vt) = ChonHoSo();
        var coMa = ds.FindAll(h => h.Ma != "");
        if (coMa.Count > 0)
        {
            var duoi = vt is not null ? $" tại {vt.Ma}" : ": " + string.Join(", ", coMa.Select(h => h.Ma));
            Ghi(HD.IN_NHAN, "ho_so.HoSo", moTa: $"In nhãn QR cho {coMa.Count} hồ sơ" + (duoi.Length > 450 ? duoi[..450] : duoi));
        }
        return Ve("ho_so/nhan_qr.html", new() { ["nhan"] = coMa.Select(h => new Tui { ["hs"] = h, ["qr"] = MaQr.Svg(h.Ma, 4) }).ToList(), ["thieu_ma"] = ds.FindAll(h => h.Ma == ""), ["vt"] = vt });
    }

    [Trang("ho_so_chi_tiet")]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        if (KiemXem() is { } r) return r;
        if (Db.HoSo.Any(h => h.Id == pk && h.TrangThai == TT.HUY_NHAP))
        {
            // Hồ sơ đã hủy hoặc đã xóa không còn trang riêng: báo rõ rồi về danh sách, không để trang 404.
            BaoTin("Hồ sơ này đã hủy hoặc đã xóa nên không còn trên hệ thống. Thông tin vẫn được giữ trong nhật ký.");
            return Chuyen("ho_so_ds");
        }
        var hs = Lay(Db.HoSoTrongPhamVi(Nd).Include(h => h.DonVi).Include(h => h.Phong).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).Include(h => h.LoaiHoSo!.Bang).Where(h => h.Id == pk));
        var phieu = Db.PhieuYeuCau.Where(p => p.DsHoSo.Any(h => h.Id == pk));
        var lichSu = new[] { "khai_thac.xem_tat_ca", "khai_thac.giao_nhan", "khai_thac.phe_duyet" }.Any(CoQuyen) ? phieu.OrderByDescending(p => p.Id).ToList() : [];
        var dangDung = phieu.Where(p => p.TrangThai == PhieuYeuCau.CacTrangThai.DANG_SU_DUNG && (p.HinhThuc == "TAI_CHO" || p.HinhThuc == "MANG_RA")).ThuTuMacDinh().FirstOrDefault();
        Tui? doi = null;
        if (XemHoSo.O_TRONG_KHO.Contains(hs.TrangThai) && CoQuyen(QH.NHAP_KHO) && hs.ViTriThuc is { } o && Db.ViTriTrongPhamVi(Nd, QH.NHAP_KHO).Any(v => v.Id == o.Id))
        {
            var (hop, tang) = NoiDatChoPhep(Db, Nd);
            var khoId = o.KhoGoc.Id;
            doi = new() { ["hop"] = hop.Where(h => h.ViTri.KhoId == khoId).Include(h => h.ViTri).OrderBy(h => h.Ma).ToList(), ["tang"] = tang.Where(v => v.KhoId == khoId).OrderBy(v => v.Ma).ToList() };
        }
        var suaThoiHan = CoQuyen(QH.TIEP_NHAN) && ThoiHan.LyDoKhongSua(Db, hs) is null;
        return Ve("ho_so/ho_so_chi_tiet.html", new()
        {
            ["hs"] = hs, ["sua_duoc"] = SuaDuoc(hs), ["muc_luc"] = Db.VanBanHoSo.Where(v => v.HoSoId == pk).OrderBy(v => v.Stt).ThenBy(v => v.Id).ToList(), ["vb_chon"] = ThamSo.So(Get.Lay("vb")),
            ["lich_su"] = lichSu, ["dang_dung"] = dangDung,
            ["xet_huy"] = Db.DongDanhMuc.Where(d => d.HoSoId == pk && d.ConTrongDanhMuc).Include(d => d.Dot).OrderByDescending(d => d.Id).ToList(), ["doi_noi_dat"] = doi,
            ["de_xuat"] = DeXuatXoaCua(hs), ["sua_thoi_han"] = suaThoiHan, ["them_muc_luc"] = MucLucExcel.LyDoKhongThem(Db, Nd, hs) is null,
            ["de_xuat_thoi_han"] = suaThoiHan && DeXuatThoiHan.CanDeXuat(hs) ? DeXuatThoiHan.DeXuat(hs) : null, ["in_nhan"] = hs.Ma != "" && DuocInNhan,
        });
    }

    /// <summary>Cho trang chi tiết: đề xuất đang chờ (nếu có) và có hiện nút đề xuất xóa không.</summary>
    private Tui? DeXuatXoaCua(HoSo hs) => !CoQuyen(QH.DE_XUAT_XOA) && !CoQuyen(QH.DUYET_XOA) ? null : new()
    {
        ["cho"] = Db.DeXuatXoa.Where(d => d.HoSoId == hs.Id && d.TrangThai == TX.CHO_DUYET).Include(d => d.NguoiDeXuat).ThuTuMacDinh().FirstOrDefault(),
        ["de_xuat_duoc"] = CoQuyen(QH.DE_XUAT_XOA) && HV.LyDoKhongDeXuatXoa(Db, hs) is null,
    };

    private bool SuaDuoc(HoSo hs) => hs.TrangThai switch
    {
        TT.NHAP => CoQuyen(QH.LAP, hs.DonViId),
        // Danh mục đã trình Hội đồng thì không sửa hồ sơ trong danh mục nữa.
        TT.DA_NOP_LUU or TT.TRONG_KHO or TT.CHO_TIEP_NHAN => !Db.DongDanhMuc.Any(d => d.HoSoId == hs.Id && d.ConTrongDanhMuc
            && (d.Dot.TrangThai == DotXetHuy.CacTrangThai.HOI_DONG || d.Dot.TrangThai == DotXetHuy.CacTrangThai.DA_HOP)) && CoQuyen(QH.TIEP_NHAN),
        _ => false,
    };

    [Trang("ho_so_sua", Khach = true)]
    public IActionResult Sua([FromRoute] long pk)
    {
        if (KiemDangNhap() is { } r) return r;
        var hs = Lay<HoSo>(pk);
        if (!SuaDuoc(hs)) return TuChoi("Không có quyền sửa hồ sơ ở trạng thái này");
        var nhap = hs.TrangThai == TT.NHAP;
        var tieuDe = $"Sửa {hs}";
        var form = new BieuHoSo(Db, Gui, hs, nhap, hs.Nguon == HoSo.CacNguon.DU_LIEU_CU, nhap && hs.DotNopLuuId is null && !Db.ChungTuKetThuc.Any(c => c.HoSoId == pk));
        if (!form.HopLe()) return Ve("ho_so/form.html", new() { ["form"] = form, ["tieu_de"] = form.DuLieu is null ? tieuDe : $"Sửa {hs}" });
        form.Gan();
        if (nhap) HV.ChuanBiHoSoMoi(hs);
        Db.SaveChanges();
        BaoXong("Đã lưu.");
        return Chuyen("ho_so_chi_tiet", pk);
    }

    [Trang("ho_so_huy_nhap", ChiGui = true), Quyen(QH.LAP)]
    public IActionResult HuyNhap([FromRoute] long pk)
    {
        var hs = Lay<HoSo>(pk);
        if (!CoQuyen(QH.LAP, hs.DonViId)) return TuChoi("Hồ sơ thuộc đơn vị ngoài phạm vi");
        var dotId = hs.DotNopLuuId;
        if (dotId is not null && Db.ChungTuKetThuc.Any(c => c.HoSoId == pk))
            // Hồ sơ phòng đã lập trên hệ thống: chỉ bỏ khỏi đợt, trở về danh sách hồ sơ đang lập.
            Thu(() => HV.BoKhoiDotNopLuu(Db, pk, Nd), "Đã bỏ hồ sơ khỏi đợt; hồ sơ trở về danh sách hồ sơ đang lập.");
        else Thu(() => HV.HuyNhap(Db, pk), "Đã hủy dòng nháp (vẫn lưu lại trong nhật ký).");
        return dotId is { } d ? Chuyen("dot_nop_luu_chi_tiet", d) : Chuyen("ho_so_ds");
    }

    /// <summary>Bỏ hồ sơ vào hộp/cặp/bìa khác hoặc để rời trên tầng kệ khác, trong cùng kho; ghi lý do và nhật ký.</summary>
    [Trang("ho_so_doi_noi_dat", Khach = true, ChiGui = true)]
    public IActionResult DoiNoiDat([FromRoute] long pk)
    {
        if (KiemDangNhap() is { } r) return r;
        if (!CoQuyen(QH.NHAP_KHO)) return TuChoi("Thiếu quyền nhập kho");
        var hs = Lay<HoSo>(pk);
        var (hop, tang) = NoiDatChoPhep(Db, Nd);
        var o = hs.ViTriThuc?.Id;
        if (o is null || !Db.ViTriTrongPhamVi(Nd, QH.NHAP_KHO).Any(v => v.Id == o)) return TuChoi("Hồ sơ không nằm trong kho bạn quản lý");
        Thu(() => QuanLyKho.DoiNoiDat(Db, pk, QuanLyKho.TimNoiDat(Post.Lay("noi_den", ""), hop, tang)
            ?? throw new LoiNghiepVu("Nhập số hộp/cặp/bìa hoặc mã tầng kệ cần chuyển đến."), Post.Lay("ly_do", ""), Nd), "Đã đổi nơi đặt hồ sơ.");
        return Chuyen("ho_so_chi_tiet", pk);
    }

    // ---------------- Phông ----------------

    [Trang("phong_ds"), Quyen(QH.TIEP_NHAN)]
    public IActionResult PhongDs()
    {
        var form = new BieuPhong(Db, Gui, new Phong());
        if (form.HopLe())
        {
            BaoXong($"Đã tạo {form.Luu()}.");
            var tiep = Post.Lay("tiep", "");
            return tiep != "" && Url.IsLocalUrl(tiep) ? Den(tiep) : Chuyen("phong_ds");
        }
        var dem = Db.HoSo.Where(h => h.PhongId != null).GroupBy(h => h.PhongId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var ds = Db.Phong.ThuTuMacDinh().ToList();
        foreach (var p in ds) p.SoHoSo = dem.GetValueOrDefault(p.Id);
        return Ve("ho_so/phong_ds.html", new() { ["ds"] = ds, ["form"] = form });
    }

    [Trang("phong_sua"), Quyen(QH.TIEP_NHAN)]
    public IActionResult PhongSua([FromRoute] long pk)
    {
        var p = Lay<Phong>(pk);
        var form = new BieuPhong(Db, Gui, p);
        if (!form.HopLe()) return Ve("ho_so/form.html", new() { ["form"] = form, ["tieu_de"] = $"Sửa {p}" });
        form.Luu();
        BaoXong("Đã lưu.");
        return Chuyen("phong_ds");
    }

    // ---------------- Sửa thời hạn bảo quản (từng hồ sơ / theo lô) ----------------

    private ContentResult? KiemSuaThoiHan() => CoQuyen(QH.TIEP_NHAN) ? null : TuChoi("Thiếu quyền sửa thời hạn bảo quản");

    private (HoSo Hs, IActionResult? Ve) LayDeSuaThoiHan(long pk)
    {
        var hs = Lay(Db.HoSoTrongPhamVi(Nd).Where(h => h.Id == pk));
        if (ThoiHan.LyDoKhongSua(Db, hs) is not { } lyDo) return (hs, null);
        BaoLoi($"Không sửa được thời hạn. {lyDo}");
        return (hs, Chuyen("ho_so_chi_tiet", pk));
    }

    [Trang("ho_so_sua_thoi_han")]
    public IActionResult SuaThoiHan([FromRoute] long pk)
    {
        if (KiemSuaThoiHan() is { } r) return r;
        var (hs, ve) = LayDeSuaThoiHan(pk);
        if (ve is not null) return ve;
        var form = new BieuThoiHan(Db, Gui);
        form.DatKhoiTao("can_cu", hs.ThoiHanCanCu);
        // "Sửa" từ ô đề xuất: điền sẵn đề xuất để người dùng chỉnh rồi lưu.
        if (Get.Lay("de_xuat") is { } ma && DeXuatThoiHan.DeXuat(hs).Find(d => (string?)d["ma"] == ma) is { } goi)
        {
            form.DatKhoiTao("cach", "NHAP_TAY");
            form.DatKhoiTao("thoi_han", goi["loai"]);
            form.DatKhoiTao("so_nam", goi["so_nam"]);
            form.DatKhoiTao("can_cu", goi["can_cu"]);
        }
        if (form.HopLe())
        {
            var so = 0;
            if (Thu(() => so = form.ApDung(Db, [pk], Nd)))
            {
                BaoXong(so > 0 ? "Đã sửa thời hạn bảo quản." : "Thời hạn không thay đổi.");
                return Chuyen("ho_so_chi_tiet", pk);
            }
        }
        return Ve("ho_so/thoi_han.html", new() { ["form"] = form, ["hs"] = hs });
    }

    /// <summary>Bấm "Nhập" trên đề xuất thời hạn: tính lại đề xuất phía máy chủ rồi ghi mục được chọn.</summary>
    [Trang("ho_so_nhap_de_xuat_thoi_han", ChiGui = true)]
    public IActionResult NhapDeXuatThoiHan([FromRoute] long pk)
    {
        if (KiemSuaThoiHan() is { } r) return r;
        var (hs, ve) = LayDeSuaThoiHan(pk);
        if (ve is not null) return ve;
        var ma = Post.Lay("ma");
        if (DeXuatThoiHan.DeXuat(hs).Find(d => (string?)d["ma"] == ma) is not { } goi)
        {
            BaoLoi("Đề xuất không còn phù hợp (hồ sơ đã có thời hạn hoặc tên đã đổi). Tải lại trang.");
            return Chuyen("ho_so_chi_tiet", pk);
        }
        var (soNam, hienThi, canCu) = ((int?)goi["so_nam"], (string)goi["hien_thi"]!, (string)goi["can_cu"]!);
        if (GiaTri.Dung(goi.GetValueOrDefault("the")))
        {
            // Hồ sơ phát hành thẻ: tính theo năm thẻ chấm dứt sử dụng do người dùng ghi.
            var nam = ThamSo.So(Post.Lay("nam_cham_dut", "").Trim()) is { } n and < 10000 ? (int)n : -1;
            soNam = nam < 0 ? null : DeXuatThoiHan.TheSoNam(hs, nam);
            if (soNam is null || nam < hs.NamKetThuc || soNam < CauHinh.Chung.THOI_HAN_NAM_TOI_THIEU || soNam > CauHinh.Chung.THOI_HAN_NAM_TOI_DA)
            {
                BaoLoi($"Năm thẻ chấm dứt sử dụng không hợp lệ (phải từ {hs.NamKetThuc} trở đi).");
                return Chuyen("ho_so_chi_tiet", pk);
            }
            (hienThi, canCu) = ($"{soNam} năm", DeXuatThoiHan.CanCuThe(hs, nam));
        }
        Thu(() => ThoiHan.ApDung(Db, [pk], Nd, canCu, loai: (string?)goi["loai"], soNam: soNam, chiBoRaSoatThoiHan: true, moTaLo: "nhập theo đề xuất của hệ thống"),
            $"Đã nhập thời hạn {hienThi} ({(canCu.Length > 80 ? canCu[..80] : canCu)}).");
        return Chuyen("ho_so_chi_tiet", pk);
    }

    /// <summary>Bước 1 (mở từ danh sách): chọn thời hạn. Bước 2 (xem_truoc): xem trước. Bước 3 (ap_dung): ghi.</summary>
    [Trang("ho_so_thoi_han_lo")]
    public IActionResult ThoiHanLo()
    {
        if (KiemSuaThoiHan() is { } r) return r;
        var d = LaGui ? Post : Get;
        // Tập hồ sơ được chọn: danh sách id, hoặc mọi hồ sơ khớp bộ lọc (tham số "loc").
        var (tatCa, loc) = (d.Lay("tat_ca") == "1", "");
        var q = Db.HoSoTrongPhamVi(Nd);
        if (tatCa)
        {
            var g = ThamSo.Doc(d.Lay("loc", ""));
            (q, loc) = (LocHoSo.Ap(Db, q, g, Db.PhamViXem(Nd)).Q, ThamSo.Ghi(g));
        }
        else { var ids = KhoTrang.DsId(d, ThoiHan.TOI_DA_MOT_LO + 1); q = q.Where(h => ids.Contains(h.Id)); }
        var (duoc, khong) = ThoiHan.TachSuaDuoc(Db, q);
        var (soDuoc, soKhong) = (duoc.Count(), khong.Count());
        var ve = d.Lay("ve", "");
        if (ve != "" && !Url.IsLocalUrl(ve)) ve = "";
        var quayLai = ve != "" ? ve : Url_("ho_so_ds") + (loc != "" ? "?" + loc : "");
        var tui = new Tui
        {
            ["ve"] = ve, ["tat_ca"] = tatCa, ["loc"] = loc, ["ds_id"] = tatCa ? [] : q.ThuTuMacDinh().Select(h => h.Id).ToList(), ["so_duoc"] = soDuoc, ["so_khong"] = soKhong,
            ["toi_da"] = ThoiHan.TOI_DA_MOT_LO, ["khong_mau"] = khong.Include(h => h.DonVi).ThuTuMacDinh().Take(20).ToList(), ["quay_lai"] = quayLai,
        };
        // Lần vào đầu từ trang khác (POST chỉ mang danh sách id) chưa có dữ liệu biểu mẫu: không báo lỗi ô trống.
        var form = new BieuThoiHan(Db, LaGui && (Post.Co("xem_truoc") || Post.Co("ap_dung")) ? Post : null);
        if (form.DuLieu is not null && soDuoc == 0) BaoLoi("Không có hồ sơ nào sửa được thời hạn trong lựa chọn này.");
        else if (form.HopLe())
        {
            if (Post.Co("ap_dung"))
            {
                var so = 0;
                if (soDuoc.ToString() != Post.Lay("so_xac_nhan")) BaoLoi($"Số hồ sơ đã thay đổi từ lúc xem trước (nay còn {soDuoc}). Xem trước lại.");
                else if (Thu(() => so = form.ApDung(Db, duoc.Select(h => h.Id).ToList(), Nd, $"sửa theo lô {soDuoc} hồ sơ")))
                {
                    BaoXong($"Đã sửa thời hạn {so} hồ sơ" + (so < soDuoc ? $"; {soDuoc - so} hồ sơ đã đúng thời hạn này." : "."));
                    return Den(quayLai);
                }
            }
            tui["xem_truoc"] = new Tui
            {
                ["moi"] = form.HienThiMoi,
                ["nhom_cu"] = duoc.ThuTuMacDinh().Select(h => h.ThoiHanHienThi).ToList().GroupBy(x => x).Select(g => (g.Key, N: g.Count())).OrderByDescending(x => x.N).ToList(),
                ["mau"] = duoc.Include(h => h.DonVi).OrderBy(h => h.NamKetThuc == null ? 1 : 0).ThenBy(h => h.NamKetThuc).ThenBy(h => h.Id).Take(100).ToList(),
            };
        }
        tui["form"] = form;
        return Ve("ho_so/thoi_han_lo.html", tui);
    }

    // ---------------- Đề xuất xóa hồ sơ đã duyệt hoặc đã vào kho ----------------

    private ContentResult? KiemXoa() => CoQuyen(QH.DE_XUAT_XOA) || CoQuyen(QH.DUYET_XOA) ? null : TuChoi("Thiếu quyền đề xuất hoặc duyệt xóa hồ sơ");
    private IQueryable<DeXuatXoa> DeXuatTrongPhamVi() { var pv = Db.HoSoTrongPhamVi(Nd); return Db.DeXuatXoa.Where(d => pv.Any(h => h.Id == d.HoSoId)); }

    [Trang("de_xuat_xoa_ds")]
    public IActionResult DeXuatXoaDs()
    {
        if (KiemXoa() is { } r) return r;
        var q = DeXuatTrongPhamVi().Include(d => d.HoSo).Include(d => d.NguoiDeXuat).Include(d => d.NguoiDuyet).ThuTuMacDinh();
        return Ve("ho_so/de_xuat_xoa_ds.html", new() { ["cho"] = q.Where(d => d.TrangThai == TX.CHO_DUYET).ToList(), ["da_xu_ly"] = q.Where(d => d.TrangThai != TX.CHO_DUYET).Take(50).ToList(), ["duyet_duoc"] = CoQuyen(QH.DUYET_XOA) });
    }

    [Trang("ho_so_de_xuat_xoa", ChiGui = true), Quyen(QH.DE_XUAT_XOA)]
    public IActionResult DeXuatXoaHs([FromRoute] long pk)
    {
        Lay(Db.HoSoTrongPhamVi(Nd).Where(h => h.Id == pk));
        Thu(() => HV.DeXuatXoaHoSo(Db, pk, Nd, Post.Lay("ly_do", "")), "Đã gửi đề xuất xóa. Hồ sơ vẫn giữ nguyên cho đến khi Lãnh đạo lưu trữ duyệt.");
        return Chuyen("ho_so_chi_tiet", pk);
    }

    [Trang("de_xuat_xoa_xu_ly", ChiGui = true)]
    public IActionResult DeXuatXoaXuLy([FromRoute] long pk)
    {
        if (KiemXoa() is { } r) return r;
        Lay(DeXuatTrongPhamVi().Where(d => d.Id == pk));
        var viec = Post.Lay("hanh_dong", "");
        if (Thu(() => HV.XuLyDeXuatXoa(Db, pk, Nd, viec, Post.Lay("ly_do", ""))))
            BaoXong(viec switch { "duyet" => "Đã duyệt: hồ sơ đã được xóa khỏi danh sách (nhật ký vẫn giữ).", "tu_choi" => "Đã ghi nhận không duyệt, hồ sơ giữ nguyên.", _ => "Đã rút lại đề xuất." });
        var ve = Post.Lay("ve", "");
        return ve != "" && Url.IsLocalUrl(ve) ? Den(ve) : Chuyen("de_xuat_xoa_ds");
    }
}
