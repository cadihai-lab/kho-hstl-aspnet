using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KT = KhoHstl.NghiepVu.KhaiThac;
using TH = KhoHstl.DuLieu.HoSo.CacTrangThai;
using TT = KhoHstl.DuLieu.PhieuYeuCau.CacTrangThai;

namespace KhoHstl.Trang;

public sealed class BieuPhieu : BieuMoHinh<PhieuYeuCau>
{
    public bool LapThay { get; }

    public BieuPhieu(KhoDb db, DuLieuGui? d, PhieuYeuCau p, bool lapThay, NguoiDung nd) : base(db, d, Gan(p, lapThay, nd), ["ben_ngoai", "ho_ten", "chuc_vu", "don_vi", "co_quan", "giay_gioi_thieu",
        "giay_to_tuy_than", "hinh_thuc", "muc_dich", "noi_dung", "so_luong", "han_tra", "so_van_ban", "da_duyet_van_ban", "van_ban_de_nghi", "ghi_chu"])
    {
        LapThay = lapThay;
        ThayDoan("muc_dich", 2);
        ThayDoan("noi_dung", 3);
        ThayDoan("ghi_chu", 2);
        ThayNgay("han_tra");
        O<OChon>("don_vi").Nguon(db.DonVi.Where(x => x.ConHieuLuc).OrderBy(x => x.Ma));
        if (!lapThay) foreach (var t in (string[])["ben_ngoai", "ho_ten", "don_vi", "co_quan", "giay_gioi_thieu", "giay_to_tuy_than"]) Bo(t);
        GanLop();
    }

    /// <summary>Người dùng tự lập cho mình: họ tên, đơn vị lấy theo tài khoản.</summary>
    private static PhieuYeuCau Gan(PhieuYeuCau p, bool lapThay, NguoiDung nd)
    {
        if (!lapThay) (p.HoTen, p.DonViId, p.BenNgoai, p.NguoiSuDungId) = (nd.HoTen != "" ? nd.HoTen : nd.Username, nd.DonViId, false, nd.Id);
        return p;
    }

    protected override object? SachO(string ten, object? v) => ten == "van_ban_de_nghi" ? KiemTep.Pdf(v) : v;
}

public sealed class BieuTepPdf : Bieu
{
    public BieuTepPdf(DuLieuGui? d) : base(d) { Them("tep", OTep.Tao("Bản quét đã ký (PDF)")); GanLop(); }
    protected override object? SachO(string ten, object? v) => KiemTep.Pdf(v);
}

public sealed class BieuBienBan : BieuMoHinh<BienBanHuHong>
{
    public BieuBienBan(KhoDb db, DuLieuGui? d, BienBanHuHong bb, PhieuYeuCau p) : base(db, d, bb, ["loai", "ngay", "ho_ten", "chuc_vu", "dia_chi", "don_vi_cong_tac"])
    {
        ThayNgay("ngay");
        DatKhoiTao("ngay", Gio.HomNay());
        DatKhoiTao("ho_ten", p.HoTen);
        DatKhoiTao("chuc_vu", p.ChucVu);
        DatKhoiTao("don_vi_cong_tac", p.TenDonVi);
        GanLop();
    }
}

/// <summary>Phiếu do người không có tài khoản lập (chỉ cán bộ trong Agribank). Không cho tải tệp lên khi không đăng nhập.</summary>
public sealed class BieuPhieuCongKhai : BieuMoHinh<PhieuYeuCau>
{
    public BieuPhieuCongKhai(KhoDb db, DuLieuGui? d) : base(db, d, new PhieuYeuCau(),
        ["ho_ten", "chuc_vu", "don_vi", "so_dien_thoai", "hinh_thuc", "muc_dich", "noi_dung", "so_luong", "han_tra", "so_van_ban", "da_duyet_van_ban"])
    {
        ThayDoan("muc_dich", 2);
        ThayDoan("noi_dung", 4);
        ThayNgay("han_tra");
        O<OChon>("don_vi").Nguon(db.DonVi.Where(x => x.ConHieuLuc).OrderBy(x => x.Ma));
        foreach (var t in (string[])["chuc_vu", "don_vi", "so_dien_thoai", "da_duyet_van_ban"]) this[t].Required = true;
        GanLop();
    }
}

/// <summary>Phiếu yêu cầu sử dụng tài liệu (M13), giao nhận (M14), sổ theo dõi (M12), biên bản hư hỏng/mất (M15).</summary>
public sealed class KhaiThacTrang : TrangHoSoChung
{
    private const int SO_DONG_BIEN_BAN = 5;
    private PhieuYeuCau LayPhieu(long pk) => Lay(Db.PhieuTrongPhamVi(Nd).Include(p => p.DonVi).Include(p => p.NguoiLap).Include(p => p.NguoiKiemTra).Include(p => p.NguoiDuyet).Where(p => p.Id == pk));
    private RedirectResult VePhieu(long pk) => Chuyen("phieu_chi_tiet", pk);
    private GiaoNhan LayGiaoNhan(long pk) => Lay(Db.GiaoNhan.Include(g => g.NguoiGiao).Where(g => g.PhieuId == pk));

    [Trang("phieu_ds")]
    public IActionResult Ds()
    {
        var tatCa = KT.XemTatCa(Db, Nd);
        if (!(KT.LapDuoc(Db, Nd) || tatCa)) return TuChoi("Thiếu quyền khai thác tài liệu");
        var q = Db.PhieuTrongPhamVi(Nd).Include(p => p.DonVi).AsQueryable();
        var loc = Get.Lay("loc", "");
        if (loc == "can_xu_ly")
        {
            var tt = new List<string>();
            if (CoQuyen(QK.GIAO_NHAN)) tt.AddRange([TT.CHO_KIEM_TRA, TT.DA_DUYET, TT.DANG_SU_DUNG]);
            if (CoQuyen(QK.DUYET)) tt.Add(TT.CHO_DUYET);
            q = q.Where(p => tt.Contains(p.TrangThai));
        }
        else if (loc == "qua_han") q = q.QuaHan();
        else if (TT.TatCa.Co(loc)) q = q.Where(p => p.TrangThai == loc);
        // Mở từ biểu đồ Thống kê: phiếu đã giao tài liệu trong kỳ (và có hồ sơ của đơn vị đang xem, nếu có).
        var ky = ThamSo.KhoangNgay(Get.Lay("tu"), Get.Lay("den"));
        var ts = new List<(string, object?)>();
        if (loc != "") ts.Add(("loc", loc));
        string? locDv = null;
        if (ky is { } k)
        {
            var (a, b) = ThamSo.ThoiDiem(k);
            q = q.Where(p => p.GiaoNhan!.ThoiGianGiao >= a && p.GiaoNhan.ThoiGianGiao < b);
            ts.AddRange([("tu", k.Item1.ToString("yyyy-MM-dd")), ("den", k.Item2.ToString("yyyy-MM-dd"))]);
            if (LocDonVi is { } dv)
            {
                var ids = DonVi.DsIdLocTheoId(Db, dv);
                q = q.Where(p => p.DsHoSo.Any(h => ids.Contains(h.DonViId)));
                ts.Add(("don_vi", locDv = LayGet("don_vi")));
            }
        }
        return Ve("khai_thac/phieu_ds.html", new()
        {
            ["trang"] = new TrangDs<PhieuYeuCau>(q.ThuTuMacDinh(), 50, Get.Lay("trang")), ["loc"] = loc, ["ds_trang_thai"] = TT.TatCa, ["tham_so"] = ThamSo.Noi(ts), ["ky"] = ky, ["loc_dv"] = locDv,
            ["so_qua_han"] = Db.PhieuTrongPhamVi(Nd).QuaHan().Count(), ["hom_nay"] = Gio.HomNay(), ["xem_tat_ca"] = tatCa, ["lap"] = KT.LapDuoc(Db, Nd),
        });
    }

    private IActionResult Bieu(PhieuYeuCau? cu, string tieuDe)
    {
        var lapThay = CoQuyen(QK.LAP_THAY);
        if (!KT.LapDuoc(Db, Nd)) return TuChoi("Thiếu quyền lập phiếu yêu cầu");
        var form = new BieuPhieu(Db, Gui, cu ?? new PhieuYeuCau { NguoiLapId = Nd.Id }, lapThay, Nd);
        if (cu is null && !LaGui && !lapThay) form.DatKhoiTao("chuc_vu", Nd.ChucVu);
        if (!form.HopLe()) return Ve("khai_thac/phieu_form.html", new() { ["form"] = form, ["tieu_de"] = tieuDe });
        var p = form.Luu();
        BaoXong("Đã lưu phiếu. Kiểm tra lại rồi bấm Gửi.");
        return VePhieu(p.Id);
    }

    [Trang("phieu_them")]
    public IActionResult Them() => Bieu(null, "Lập phiếu yêu cầu sử dụng tài liệu");

    [Trang("phieu_sua")]
    public IActionResult Sua([FromRoute] long pk)
    {
        var p = LayPhieu(pk);
        return p.NguoiLapId != Nd.Id || !p.SuaDuoc ? TuChoi("Chỉ người lập sửa được phiếu đang lập hoặc bị trả lại") : Bieu(p, $"Sửa {p}");
    }

    [Trang("phieu_chi_tiet")]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        var p = LayPhieu(pk);
        var gn = Db.GiaoNhan.Include(g => g.NguoiGiao).Include(g => g.NguoiNhanLai).FirstOrDefault(g => g.PhieuId == pk);
        return Ve("khai_thac/phieu_chi_tiet.html", new()
        {
            ["p"] = p, ["gn"] = gn, ["ds_ho_so"] = HoSoCuaPhieu(pk), ["bien_ban"] = gn is null ? [] : Db.BienBanHuHong.Where(b => b.GiaoNhanId == gn.Id).ThuTuMacDinh().ToList(), ["la_nguoi_lap"] = p.NguoiLapId == Nd.Id,
            ["kiem_tra"] = p.TrangThai == TT.CHO_KIEM_TRA && CoQuyen(QK.GIAO_NHAN), ["duyet"] = p.TrangThai == TT.CHO_DUYET && CoQuyen(QK.DUYET), ["giao_nhan"] = CoQuyen(QK.GIAO_NHAN),
            ["qua_han"] = p.TrangThai == TT.DANG_SU_DUNG && p.HanTra < Gio.HomNay(), ["form_tep"] = new BieuTepPdf(null),
        });
    }

    private List<HoSo> HoSoCuaPhieu(long pk) => Db.HoSo.Where(h => h.DsPhieuKhaiThac.Any(p => p.Id == pk)).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).Include(h => h.Phong).Include(h => h.DonVi).ThuTuMacDinh().ToList();

    /// <summary>Một bước của luồng: báo lỗi nghiệp vụ, quay lại chi tiết phiếu.</summary>
    private IActionResult Buoc(long pk, string? quyen, string thieu, Action viec, string xong)
    {
        LayPhieu(pk);
        if (quyen is not null && !CoQuyen(quyen)) return TuChoi(thieu);
        Thu(viec, xong);
        return VePhieu(pk);
    }

    [Trang("phieu_gui", ChiGui = true)]
    public IActionResult Gui_([FromRoute] long pk) => Buoc(pk, null, "", () => KT.Gui(Db, pk, Nd), "Đã gửi người quản lý kho.");
    [Trang("phieu_huy", ChiGui = true)]
    public IActionResult Huy([FromRoute] long pk) => Buoc(pk, null, "", () => KT.Huy(Db, pk, Nd, Post.Lay("ly_do", "")), "Đã hủy phiếu.");

    [Trang("phieu_kiem_tra", ChiGui = true)]
    public IActionResult KiemTra([FromRoute] long pk)
    {
        var dat = Post.Lay("ket_qua") == "dat";
        return Buoc(pk, QK.GIAO_NHAN, "Thiếu quyền kiểm tra phiếu", () => KT.KiemTraPhieu(Db, pk, Nd, dat, Post.Lay("y_kien", "")), dat ? "Đã trình Lãnh đạo lưu trữ duyệt." : "Đã trả lại người lập để bổ sung.");
    }

    [Trang("phieu_duyet", ChiGui = true)]
    public IActionResult Duyet([FromRoute] long pk)
    {
        var dongY = Post.Lay("ket_qua") == "dong_y";
        return Buoc(pk, QK.DUYET, "Thiếu quyền duyệt phiếu", () => KT.Duyet(Db, pk, Nd, dongY, Post.Lay("y_kien", "")), dongY ? "Đã duyệt." : "Đã ghi không duyệt.");
    }

    [Trang("phieu_nhan_lai", ChiGui = true)]
    public IActionResult NhanLai([FromRoute] long pk) => Buoc(pk, QK.GIAO_NHAN, "Thiếu quyền nhận lại tài liệu",
        () => KT.NhanLai(Db, pk, Nd, Post.Lay("nguoi_tra", ""), Post.Lay("chuc_vu_tra", ""), Post.Lay("tinh_trang", ""), Post.Lay("da_kiem_tung_to", "") != ""), "Đã nhận lại tài liệu. In phần hoàn trả của M14 để ký.");

    [Trang("phieu_giao")]
    public IActionResult Giao([FromRoute] long pk)
    {
        var p = LayPhieu(pk);
        if (!CoQuyen(QK.GIAO_NHAN)) return TuChoi("Thiếu quyền giao tài liệu");
        if (p.TrangThai != TT.DA_DUYET)
        {
            BaoLoi("Phiếu chưa được duyệt.");
            return VePhieu(pk);
        }
        var chon = (LaGui ? Post.LayHet("ho_so") : []).Concat(Get.LayHet("chon")).Select(x => ThamSo.So(x)).OfType<long>().ToHashSet();
        if (LaGui && Post.Co("giao"))
        {
            var chuSo = Post.Lay("so_luong", "").Trim();
            var so = 0;
            if (chuSo != "" && !int.TryParse(chuSo, out so)) BaoLoi("Số lượng phải là số.");
            else if (Thu(() => KT.Giao(Db, pk, Nd, Db.HoSo.Where(h => chon.Contains(h.Id)).Select(h => h.Id).ToList(), so, Post.Lay("nguoi_ky_ban_sao", ""), Post.Lay("ghi_chu", "")),
                "Đã giao tài liệu và ghi sổ M12. In M14 để hai bên ký.")) return VePhieu(pk);
        }
        var coLoc = new[] { "q", "hop", "phong", "loai" }.Any(k => Get.Lay(k, "") != "");
        static IQueryable<HoSo> Kem(IQueryable<HoSo> q) => q.Include(h => h.Hop!.ViTri).Include(h => h.ViTri).Include(h => h.Phong).Include(h => h.DonVi);
        return Ve("khai_thac/giao.html", new()
        {
            ["p"] = p, ["ket_qua"] = coLoc ? Kem(LocHoSo.Ap(Db, Db.HoSo.Where(h => h.TrangThai != TH.HUY_NHAP), Get, null).Q).ThuTuMacDinh().Take(100).ToList() : [], ["co_loc"] = coLoc,
            ["dang_dung"] = Db.HoSo.DangSuDung().Select(h => h.Id).ToHashSet(), ["da_chon"] = Kem(Db.HoSo.Where(h => chon.Contains(h.Id))).ThuTuMacDinh().ToList(), ["chon"] = chon,
            ["q"] = Get.Lay("q", ""), ["hop"] = Get.Lay("hop", ""),
        });
    }

    [Trang("bien_ban_them")]
    public IActionResult BienBanThem([FromRoute] long pk)
    {
        var p = LayPhieu(pk);
        if (!CoQuyen(QK.GIAO_NHAN)) return TuChoi("Thiếu quyền lập biên bản");
        var gn = LayGiaoNhan(pk);
        var form = new BieuBienBan(Db, Gui, new BienBanHuHong { GiaoNhanId = gn.Id, NguoiLapId = Nd.Id }, p);
        if (form.HopLe())
        {
            var dong = Enumerable.Range(0, SO_DONG_BIEN_BAN).Select(i => new DongBienBan
            {
                SoKyHieu = Post.Lay($"so_ky_hieu_{i}", "").Trim(), TrichYeu = Post.Lay($"trich_yeu_{i}", "").Trim(), SoTrang = (int?)ThamSo.So(Post.Lay($"so_trang_{i}", "").Trim()), GhiChu = Post.Lay($"ghi_chu_{i}", "").Trim(),
            }).ToList();
            try
            {
                KT.LapBienBan(Db, form.DoiTuong, dong);
                BaoXong("Đã lập biên bản. In M15, xin ý kiến Lãnh đạo lưu trữ.");
                return Chuyen("bien_ban_in", form.DoiTuong.Id);
            }
            catch (LoiNghiepVu e) { form.ThemLoi(null, e.Message); }
        }
        return Ve("khai_thac/bien_ban_form.html", new() { ["form"] = form, ["p"] = p, ["so_dong"] = Enumerable.Range(0, SO_DONG_BIEN_BAN).ToList() });
    }

    // ---------------- Tệp và bản in ----------------

    private BienBanHuHong LayBienBan(long pk, string? id) { var i = ThamSo.So(id); return Lay(Db.BienBanHuHong.Where(b => b.GiaoNhan.PhieuId == pk && b.Id == i)); }

    [Trang("tep_xem")]
    public IActionResult TepXem([FromRoute] long pk, [FromRoute] string loai)
    {
        var p = LayPhieu(pk);
        return XemPdf(loai switch
        {
            "de_nghi" => p.VanBanDeNghi, "m13" => p.BanQuet, "m14" => LayGiaoNhan(pk).BanQuet, "m15" => LayBienBan(pk, Get.Lay("id")).BanQuet, _ => throw new KhongTimThay(),
        }, $"{loai}_{pk}.pdf");
    }

    /// <summary>Tải bản quét đã ký: M13 (người lập hoặc người quản lý kho), M14, M15 (người quản lý kho).</summary>
    [Trang("tep_tai_len", ChiGui = true)]
    public IActionResult TepTaiLen([FromRoute] long pk, [FromRoute] string loai)
    {
        var p = LayPhieu(pk);
        var giaoNhan = CoQuyen(QK.GIAO_NHAN);
        var form = new BieuTepPdf(Post);
        Action<IFormFile> luu;
        if (loai == "m13" && (p.NguoiLapId == Nd.Id || giaoNhan)) luu = f => p.BanQuet = TepLuu.Luu(f, "PhieuYeuCau.BanQuet");
        else if (loai == "m14" && giaoNhan) { var gn = LayGiaoNhan(pk); luu = f => gn.BanQuet = TepLuu.Luu(f, "GiaoNhan.BanQuet"); }
        else if (loai == "m15" && giaoNhan) { var bb = LayBienBan(pk, Post.Lay("id")); luu = f => bb.BanQuet = TepLuu.Luu(f, "BienBanHuHong.BanQuet"); }
        else return TuChoi("Không có quyền tải bản quét này");
        if (form.HopLe())
        {
            luu(form.Lay<IFormFile>("tep")!);
            Db.SaveChanges();
            BaoXong("Đã lưu bản quét.");
        }
        else BaoLoi(string.Join(" ", form.MoiLoi));
        return VePhieu(pk);
    }

    [Trang("phieu_in")]
    public IActionResult In([FromRoute] long pk, [FromRoute] string mau)
    {
        var p = LayPhieu(pk);
        if (mau is not ("m13" or "m14")) throw new KhongTimThay();
        var gn = mau == "m14" ? LayGiaoNhan(pk) : Db.GiaoNhan.Include(g => g.NguoiGiao).FirstOrDefault(g => g.PhieuId == pk);
        return Ve($"khai_thac/in_{mau}.html", new() { ["p"] = p, ["gn"] = gn, ["ds_ho_so"] = HoSoCuaPhieu(pk), ["ten_don_vi"] = Db.TenChiNhanh() });
    }

    [Trang("bien_ban_in")]
    public IActionResult BienBanIn([FromRoute] long pk)
    {
        var bb = Lay(Db.BienBanHuHong.Include(b => b.GiaoNhan.Phieu).Where(b => b.Id == pk));
        LayPhieu(bb.GiaoNhan.PhieuId); // kiểm tra phạm vi
        return Ve("khai_thac/in_m15.html", new() { ["bb"] = bb, ["ten_don_vi"] = Db.TenChiNhanh(), ["khong_quoc_hieu"] = false });
    }

    [Trang("so_m12")]
    public IActionResult SoM12()
    {
        if (!KT.XemTatCa(Db, Nd)) return TuChoi("Thiếu quyền xem sổ theo dõi sử dụng tài liệu");
        var ds = Db.GiaoNhan.Include(g => g.Phieu.DonVi).Include(g => g.Phieu.NguoiDuyet).AsQueryable();
        var nam = Get.Lay("nam", "");
        if (ThamSo.So(nam) is { } n and >= 1 and <= 9998)
        {
            var (a, b) = ThamSo.ThoiDiem((new DateOnly((int)n, 1, 1), new DateOnly((int)n, 12, 31)));
            ds = ds.Where(g => g.ThoiGianGiao >= a && g.ThoiGianGiao < b);
        }
        return Ve("khai_thac/so_m12.html", new() { ["ds"] = ds.OrderBy(g => g.ThoiGianGiao).ThenBy(g => g.Id).ToList(), ["nam"] = nam });
    }
}

/// <summary>Tra cứu hồ sơ toàn chi nhánh (phải đăng nhập) và lập phiếu yêu cầu (không cần tài khoản), chỉ máy trong mạng nội bộ.
/// Tra cứu chỉ hiện mã, tiêu đề, năm, đơn vị, thời hạn: không hiện nơi đặt, ghi chú, nội dung sổ cũ.</summary>
public sealed class CongKhaiTrang : TrangWeb
{
    private const int TOI_DA_CHON = 50;
    private static readonly string[] HIEN_THI = [TH.DA_NOP_LUU, TH.TRONG_KHO, TH.CHO_HUY];
    private ContentResult? KiemMang() => MangNoiBo.Co(Db.NguCanh.Ip) ? null : Ve("khai_thac/cong_khai_ngoai_mang.html", ma: 403);

    [Trang("tra_cuu_cong_khai")]
    public IActionResult TraCuu()
    {
        if (KiemMang() is { } r) return r;
        var (q, nam) = (LayGet("q"), LayGet("nam"));
        if (q.Length > 200) q = q[..200];
        if (nam.Length > 4) nam = nam[..4];
        List<HoSo>? kq = null;
        var nhieu = false;
        var n = ThamSo.So(nam);
        if (q.Length >= 2 || n is not null)
        {
            // Chỉ tìm trên mã và tiêu đề (đúng các trường được hiện), không tìm trong ghi chú hay mục lục văn bản.
            var ds = Db.HoSo.Where(h => HIEN_THI.Contains(h.TrangThai));
            foreach (var t in TimKiem.Tach(q, null).Tu) ds = ds.Where(TimKiem.CotCongKhai(t.Chu));
            if (n is not null) ds = ds.Where(h => h.NamKetThuc == n);
            var max = CauHinh.Chung.TRA_CUU_CONG_KHAI_TOI_DA;
            kq = ds.Include(h => h.DonVi).OrderBy(h => h.NamKetThuc == null ? 0 : 1).ThenByDescending(h => h.NamKetThuc).ThenBy(h => h.Ma).ThenBy(h => h.Id).Take(max + 1).ToList();
            nhieu = kq.Count > max;
            if (nhieu) kq.RemoveAt(max);
        }
        return Ve("khai_thac/cong_khai_tra_cuu.html", new() { ["q"] = q, ["nam"] = nam, ["ket_qua"] = kq, ["nhieu_qua"] = nhieu, ["toi_da_chon"] = TOI_DA_CHON });
    }

    [Trang("lap_phieu_cong_khai", Khach = true)]
    public IActionResult LapPhieu()
    {
        if (KiemMang() is { } r) return r;
        var form = new BieuPhieuCongKhai(Db, Gui);
        var ids = Get.LayHet("hs").Select(x => ThamSo.So(x)).OfType<long>().Take(TOI_DA_CHON).ToList();
        if (ids.Count > 0 && NdHoacKhach is not null) // chưa đăng nhập thì không điền sẵn, tránh dò tiêu đề theo số hồ sơ
        {
            var ds = Db.HoSo.Where(h => ids.Contains(h.Id) && HIEN_THI.Contains(h.TrangThai)).OrderBy(h => h.Ma).ThenBy(h => h.Id).ToList();
            form.DatKhoiTao("noi_dung", string.Join("\n", ds.Select(h => $"{h.Ma} - {h.TieuDe}".Trim(' ', '-'))));
            form.DatKhoiTao("so_luong", ds.Count > 0 ? ds.Count : null);
        }
        if (form.HopLe())
        {
            var p = form.DoiTuong;
            try
            {
                KT.LapKhongDangNhap(Db, p, Db.NguCanh.Ip);
                BaoXong($"Đã gửi Phiếu yêu cầu số {p.Id}. Cán bộ lưu trữ sẽ kiểm tra và liên hệ qua số {p.SoDienThoai}. Khi nhận tài liệu, anh/chị mang theo giấy tờ để đối chiếu và ký biên bản giao nhận.");
                return Chuyen(NdHoacKhach is not null ? "tra_cuu_cong_khai" : "trang_chu");
            }
            catch (LoiNghiepVu e)
            {
                foreach (var (k, l) in e.TheoO) form.ThemLoi(k, l);
                if (e.TheoO.Count == 0) form.ThemLoi(null, [.. e.CacLoi]);
            }
        }
        return Ve("khai_thac/cong_khai_phieu.html", new() { ["form"] = form });
    }
}
