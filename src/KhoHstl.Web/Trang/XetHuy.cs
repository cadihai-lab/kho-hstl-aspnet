using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LT = KhoHstl.DuLieu.TepDot.CacLoai;
using TT = KhoHstl.DuLieu.DotXetHuy.CacTrangThai;
using XH = KhoHstl.NghiepVu.XetHuy;

namespace KhoHstl.Trang;

public sealed class BieuDotHuy : BieuMoHinh<DotXetHuy>
{
    public BieuDotHuy(KhoDb db, DuLieuGui? d, DotXetHuy dot, NguoiDung nd, bool suaPhamVi = true) : base(db, d, dot, ["ten", "nam_xet", "chi_nhanh", "phong", "ten_phong_khoi", "thuoc_doi_tuong_tham_dinh",
        "tm_hinh_thanh", "tm_tong_so_xac_dinh", "tm_tong_so_chinh_ly", "tm_thoi_gian", "tm_nhom_het_han", "tm_nhom_trung_lap", "tm_nhom_khac"])
    {
        foreach (var t in (string[])["tm_hinh_thanh", "tm_nhom_het_han", "tm_nhom_trung_lap", "tm_nhom_khac"]) ThayDoan(t, 2);
        // Chi nhánh: chỉ chọn trong phạm vi của người lập (mỗi chi nhánh là một khối riêng).
        var pv = db.PhamViHopNhat(nd, QX.LAP);
        var cn = db.DonVi.Where(x => x.Loai == DonVi.CacLoai.CHI_NHANH && x.ConHieuLuc && (pv == null || pv.Contains(x.Id))).OrderBy(x => x.Ma).ToList();
        O<OChon>("chi_nhanh").Nguon(cn);
        this["chi_nhanh"].Required = false;
        O<OChon>("chi_nhanh").NhanTrong = cn.Count == 1 ? null : "---------";
        _mot = cn.Count == 1 ? cn[0] : null;
        O<OChon>("phong").Nguon(db.Phong.OrderBy(p => p.So));
        if (LaMoi) DatKhoiTao("nam_xet", Gio.HomNay().Year);
        if (!suaPhamVi) foreach (var t in (string[])["nam_xet", "phong", "chi_nhanh"]) Bo(t); // đã có hồ sơ trong danh mục
        GanLop();
    }

    private readonly DonVi? _mot;

    protected override object? SachO(string ten, object? v) => ten switch
    {
        "chi_nhanh" => v ?? _mot ?? throw new LoiO("Chọn chi nhánh của đợt xét hủy."),
        "nam_xet" when v is long n && n > Gio.HomNay().Year => throw new LoiO("Năm xét hủy không được sau năm hiện tại."),
        _ => v,
    };
}

public sealed class BieuHoiDong : BieuMoHinh<DotXetHuy>
{
    public BieuHoiDong(KhoDb db, DuLieuGui? d, DotXetHuy dot) : base(db, d, dot, ["qd_hoi_dong_so", "ngay_hop", "noi_hop", "can_cu_hop", "y_kien_hop", "bieu_quyet"])
    {
        ThayNgay("ngay_hop");
        ThayDoan("y_kien_hop", 8);
        GanLop();
    }

    protected override object? SachO(string ten, object? v) => ten == "ngay_hop" && v is DateTime t && t > Gio.BayGio() ? throw new LoiO("Thời gian họp không được sau hiện tại.") : v;
}

public sealed class BieuThanhVien : BieuMoHinh<ThanhVienHoiDong>
{
    public BieuThanhVien(KhoDb db, DuLieuGui? d, DotXetHuy dot) : base(db, d, new ThanhVienHoiDong(), ["nguoi_dung", "ho_ten", "chuc_vu", "vai_tro"])
    {
        O<OChon>("nguoi_dung").Nguon(XH.TaiKhoanChonDuoc(db, dot), u => string.Join(" - ", new[] { u.HoTen != "" ? u.HoTen : u.Username, u.ChucVu, u.DonVi?.Ten ?? "", u.Username }.Where(x => x != "")));
        O<OChon>("nguoi_dung").NhanTrong = "Chưa có tài khoản";
        foreach (var t in (string[])["ho_ten", "chuc_vu"]) // chọn tài khoản thì được bỏ trống: lấy theo tài khoản
        {
            this[t].Required = false;
            this[t].Attrs["placeholder"] = "Để trống: lấy theo tài khoản";
        }
        DatKhoiTao("vai_tro", ThanhVienHoiDong.CacVaiTro.UY_VIEN);
        GanLop();
    }

    protected override void SachChung()
    {
        if (Lay<NguoiDung>("nguoi_dung") is { } u)
        {
            if (Chu("ho_ten") == "") DaSach["ho_ten"] = u.HoTen != "" ? u.HoTen : u.Username;
            if (Chu("chuc_vu") == "") DaSach["chuc_vu"] = string.Join(", ", new[] { u.ChucVu, u.DonVi?.Ten ?? "" }.Where(x => x != ""));
        }
        if (Chu("ho_ten") == "" || Chu("chuc_vu") == "") throw new LoiO("Chọn tài khoản, hoặc ghi đủ họ tên và chức vụ.");
    }
}

public sealed class BieuTepHuy : Bieu
{
    public BieuTepHuy(DuLieuGui? d) : base(d)
    {
        Them("loai", OChon.TuLuaChon("Loai", LT.TatCa));
        Them("tep", OTep.Tao("Bản quét (PDF)"));
        GanLop();
    }
    protected override object? SachO(string ten, object? v) => ten == "tep" ? KiemTep.Pdf(v) : v;
}

public sealed class BieuQuyetDinh : Bieu
{
    public BieuQuyetDinh(DuLieuGui? d) : base(d)
    {
        Them("so", OChu.Tao("Số quyết định hủy", 60));
        Them("ngay", ONgay.Tao("Ngày quyết định")).KhoiTao = Gio.HomNay();
        Them("nguoi_ky", OChu.Tao("Người ký (họ tên, chức vụ)", 200));
        GanLop();
    }
}

public sealed class BieuBanGiao : Bieu
{
    public BieuBanGiao(DuLieuGui? d) : base(d)
    {
        Them("ngay", ONgay.Tao("Ngày bàn giao")).KhoiTao = Gio.HomNay();
        Them("ben_giao", ODoan.Tao("Bên giao (lưu trữ hiện hành): mỗi dòng họ tên - chức vụ", dong: 2));
        Them("ben_nhan", ODoan.Tao("Bên nhận (đại diện Hội đồng): mỗi dòng họ tên - chức vụ", dong: 2));
        GanLop();
    }
}

public sealed class BieuDaHuy : Bieu
{
    public BieuDaHuy(DuLieuGui? d) : base(d)
    {
        Them("ngay", ONgay.Tao("Ngày hủy")).KhoiTao = Gio.HomNay();
        Them("noi", OChu.Tao("Nơi tiêu hủy", 255));
        Them("phuong_phap", OChu.Tao("Phương pháp hủy (nghiền bột giấy, cắt nhỏ…)", 255));
        Them("thanh_phan", ODoan.Tao("Thành phần tham gia (mỗi dòng: họ tên - đơn vị)", dong: 4));
        GanLop();
    }
}

/// <summary>Xét hủy tài liệu hết thời hạn, trùng lặp (M16–M21) và phần việc của Hội đồng xét hủy.</summary>
public sealed partial class XetHuyTrang : TrangHoSoChung
{
    private bool XemDuoc => CoQuyen(QX.LAP) || CoQuyen(QX.THUC_HIEN) || CoQuyen(QX.XEM);
    private ContentResult? KiemXemHuy() => XemDuoc ? null : TuChoi("Thiếu quyền xem xét hủy tài liệu");
    private ContentResult? KiemLap() => CoQuyen(QX.LAP) ? null : TuChoi("Thiếu quyền lập hồ sơ xét hủy");
    private ContentResult? KiemThucHien() => CoQuyen(QX.THUC_HIEN) ? null : TuChoi("Thiếu quyền bàn giao, tiêu hủy tài liệu");
    /// <summary>null: xem được mọi chi nhánh.</summary>
    private HashSet<long>? PhamVi => Db.PhamViHopNhat(Nd, QX.LAP, QX.THUC_HIEN, QX.XEM);
    private DotXetHuy LayDot(long pk) => Lay(Db.XetHuyTrongPhamVi(Nd).Include(d => d.Phong).Include(d => d.ChiNhanh).Include(d => d.NguoiLap).Where(d => d.Id == pk));
    private IQueryable<DongDanhMuc> Dong(long pk) => Db.DongDanhMuc.Where(d => d.DotId == pk && d.ConTrongDanhMuc).Include(d => d.HoSo.Hop).Include(d => d.HoSo.ViTri).Include(d => d.HoSo.DonVi).Include(d => d.HoSo.Phong).ThuTuMacDinh();
    private List<ThanhVienHoiDong> ThanhVien(long pk) => Db.ThanhVienHoiDong.Where(t => t.DotId == pk && t.ConHieuLuc).Include(t => t.NguoiDung).ThuTuMacDinh().ToList();
    private RedirectResult VeDot(long pk) => Chuyen("dot_xet_huy_chi_tiet", pk);
    private static IQueryable<HoSo> TrongPv(IQueryable<HoSo> q, HashSet<long>? pv) => pv is null ? q : q.Where(h => pv.Contains(h.DonViId));

    [GeneratedRegex(@"-\d{4}-\d{1,6}[A-Z]?\n?\z")] private static partial Regex DuoiMa();
    private sealed record NhomHoSoThieu(string DonVi, string Loai, string ThoiHan, List<long> Ids) { public int So => Ids.Count; }

    /// <summary>Gom hồ sơ thành nhóm (đơn vị, loại theo ký hiệu, thời hạn hiện tại) để gán mục danh mục một lần. "Loại theo ký hiệu" là ký hiệu bỏ
    /// đuôi -năm-số thứ tự (VH-KTNQ-NK-2016-0001 → VH-KTNQ-NK): chỉ để gom cho dễ nhìn, hệ thống không suy ra thời hạn từ đó.</summary>
    private static List<NhomHoSoThieu> GomNhom(IQueryable<HoSo> q) =>
        [.. q.OrderBy(h => h.Id).Select(h => new { h.Id, h.DonViId, h.DonVi.Ten, h.Ma, h.ThoiHanHienThi }).ToList()
            .GroupBy(h => (h.DonViId, h.Ten, Loai: h.Ma != "" ? DuoiMa().Replace(h.Ma, "") : "(chưa có ký hiệu)", h.ThoiHanHienThi))
            .Select(g => new NhomHoSoThieu(g.Key.Ten, g.Key.Loai, g.Key.ThoiHanHienThi, [.. g.Select(h => h.Id)]))
            .OrderBy(g => g.DonVi, ThuTuPython.Chung).ThenBy(g => g.Loai, ThuTuPython.Chung).ThenBy(g => g.ThoiHan, ThuTuPython.Chung)];

    /// <summary>Danh sách hồ sơ đã hết thời hạn bảo quản (hằng năm, QĐ 424 Đ33 k3) và nhóm không tự xác định được.</summary>
    [Trang("het_han")]
    public IActionResult HetHan()
    {
        if (KiemXemHuy() is { } r) return r;
        var nay = Gio.HomNay().Year;
        var nam = ThamSo.So(Get.Lay("nam", "")) is { } n && n > 1900 && n <= nay ? (int)n : nay;
        var nhom = Get.Lay("nhom", "");
        var khac = XH.KhongTuXacDinh(Db);
        if (!khac.TryGetValue(nhom, out var q)) (nhom, q) = ("", XH.HetHan(Db, nam));
        var pv = PhamVi;
        var dangXet = Db.HoSo.DangXetHuy().Select(h => h.Id);
        q = TrongPv(q, pv).Where(h => !dangXet.Contains(h.Id));
        var (dv, phong) = (Get.Lay("don_vi", ""), Get.Lay("phong", ""));
        if (ThamSo.So(dv) is { } d) { var ids = DonVi.DsIdLocTheoId(Db, d); q = q.Where(h => ids.Contains(h.DonViId)); }
        if (ThamSo.So(phong) is { } p) q = q.Where(h => h.PhongId == p);
        var ts = new List<(string, object?)> { ("nam", nam), ("nhom", nhom), ("don_vi", dv), ("phong", phong) }.FindAll(x => x.Item2 is not "");
        return Ve("xet_huy/het_han.html", new()
        {
            ["nhom_ds"] = nhom != "" ? GomNhom(q) : [], ["sua_duoc"] = CoQuyen(QH.TIEP_NHAN),
            ["trang"] = new TrangDs<HoSo>(q.Include(h => h.DonVi).Include(h => h.Phong).Include(h => h.Hop).Include(h => h.ViTri).OrderBy(h => h.DonVi.Ma).ThenBy(h => h.NamKetThuc == null ? 1 : 0).ThenBy(h => h.NamKetThuc).ThenBy(h => h.Id), 50, Get.Lay("trang")),
            ["nam"] = nam, ["nhom"] = nhom, ["don_vi"] = dv, ["phong"] = phong, ["so_het_han"] = TrongPv(XH.HetHan(Db, nam), pv).Count(h => !dangXet.Contains(h.Id)),
            ["so_khac"] = khac.ToDictionary(x => x.Key, x => (object?)TrongPv(x.Value, pv).Count()), ["ds_don_vi"] = Db.DonVi.Where(x => pv == null || pv.Contains(x.Id)).OrderBy(x => x.Ma).ToList(),
            ["ds_phong"] = Db.Phong.OrderBy(x => x.So).ToList(), ["tham_so"] = ThamSo.Noi(ts), ["lap"] = CoQuyen(QX.LAP), ["cong_them"] = Db.CauHinhChung.HO_SO_HET_HAN_CONG_THEM_NAM,
            ["dot_mo"] = Db.XetHuyTrongPhamVi(Nd).Where(x => x.TrangThai == TT.LAP_DANH_MUC).ThuTuMacDinh().ToList(),
        });
    }

    [Trang("dot_xet_huy_ds")]
    public IActionResult Ds() => KiemXemHuy() ?? Ve("xet_huy/dot_ds.html", new()
    {
        ["ds"] = Db.XetHuyTrongPhamVi(Nd).Include(d => d.Phong).Include(d => d.ChiNhanh).ThuTuMacDinh().ToList(), ["lap"] = CoQuyen(QX.LAP), ["qua_han"] = XH.QuaHanHuy(Db).Select(d => d.Id).ToHashSet(),
    });

    [Trang("dot_xet_huy_them")]
    public IActionResult Them()
    {
        if (KiemLap() is { } r) return r;
        var form = new BieuDotHuy(Db, Gui, new DotXetHuy { NguoiLapId = Nd.Id }, Nd);
        if (!form.HopLe()) return Ve("xet_huy/form.html", new() { ["form"] = form, ["tieu_de"] = "Tạo đợt xét hủy tài liệu" });
        form.Luu();
        BaoXong("Đã tạo đợt. Thêm hồ sơ vào danh mục.");
        return VeDot(form.DoiTuong.Id);
    }

    [Trang("dot_xet_huy_sua")]
    public IActionResult Sua([FromRoute] long pk)
    {
        if (KiemLap() is { } r) return r;
        var dot = LayDot(pk);
        if (dot.TrangThai != TT.LAP_DANH_MUC)
        {
            BaoLoi("Danh mục đã trình Hội đồng, không sửa được.");
            return VeDot(pk);
        }
        var ten = dot.ToString();
        var form = new BieuDotHuy(Db, Gui, dot, Nd, !Dong(pk).Any());
        if (!form.HopLe()) return Ve("xet_huy/form.html", new() { ["form"] = form, ["tieu_de"] = $"Sửa {ten}" });
        form.Luu();
        BaoXong("Đã lưu.");
        return VeDot(pk);
    }

    [Trang("dot_xet_huy_chi_tiet")]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        if (KiemXemHuy() is { } r) return r;
        var dot = LayDot(pk);
        var (dong, tv) = (Dong(pk).ToList(), ThanhVien(pk));
        var tep = Db.TepDot.Where(t => t.DotId == pk).Include(t => t.NguoiTai).ThuTuMacDinh().ToLookup(t => t.Loai);
        var (han, hoiDong) = (XH.HanHuy(Db, dot), dot.TrangThai == TT.HOI_DONG);
        var formTv = hoiDong && CoQuyen(QX.LAP) ? new BieuThanhVien(Db, null, dot) : null;
        return Ve("xet_huy/dot_chi_tiet.html", new()
        {
            ["dot"] = dot, ["dong"] = dong, ["tep_cho_phep"] = LT.TatCa.Where(l => TEP_BUOC[l.Item1].Buoc.Contains(dot.TrangThai) && CoQuyen(TEP_BUOC[l.Item1].Quyen)).ToList(),
            ["so_giu_lai"] = dong.Count(d => d.GiuLai), ["ds_tep"] = LT.TatCa.Select(l => (l.Item1, l.Item2, tep[l.Item1].ToList())).ToList(), ["thanh_vien"] = tv, ["la_thanh_vien"] = tv.Find(t => t.NguoiDungId == Nd.Id),
            ["so_da_gui"] = tv.Count(t => t.GuiLuc is not null), ["can_tong_hop"] = XH.CanTongHop(dot, tv),
            ["ds_tai_khoan"] = formTv is null ? [] : formTv.O<OChon>("nguoi_dung").Ds.Select(m => (m.Ma, m.Nhan)).Prepend(("", "Chưa có tài khoản")).ToList(),
            ["loi_hoi_dong"] = hoiDong ? XH.KiemTraHoiDong(Db, pk) : [], ["lap"] = CoQuyen(QX.LAP), ["thuc_hien"] = CoQuyen(QX.THUC_HIEN), ["form_hoi_dong"] = hoiDong ? new BieuHoiDong(Db, null, dot) : null,
            ["form_thanh_vien"] = formTv, ["form_tep"] = new BieuTepHuy(null), ["form_qd"] = new BieuQuyetDinh(null), ["form_ban_giao"] = new BieuBanGiao(null), ["form_da_huy"] = new BieuDaHuy(null),
            ["han_huy"] = han, ["qua_han"] = han is not null && dot.TrangThai is TT.DA_QUYET_DINH or TT.DA_BAN_GIAO && Gio.HomNay() > han, ["luu_den"] = XH.LuuDenNam(Db, dot),
        });
    }

    [Trang("dot_xet_huy_them_ho_so")]
    public IActionResult ThemHoSo([FromRoute] long pk)
    {
        if (KiemLap() is { } r) return r;
        var dot = LayDot(pk);
        if (dot.TrangThai != TT.LAP_DANH_MUC)
        {
            BaoLoi("Danh mục đã trình Hội đồng.");
            return VeDot(pk);
        }
        if (LaGui)
        {
            var n = 0;
            if (Thu(() => n = XH.ThemHoSo(Db, pk, Nd, KhoTrang.DsId(Post, int.MaxValue, "ho_so"), Post.Lay("ly_do", ""), Post.Lay("giai_trinh", ""))))
            {
                BaoXong($"Đã thêm {n} hồ sơ vào danh mục.");
                return VeDot(pk);
            }
        }
        var (tim, coLoc) = (Get.Lay("che_do", "het_han") == "tim", true);
        var dangXet = Db.HoSo.DangXetHuy().Select(h => h.Id);
        IQueryable<HoSo> q;
        if (tim)
        {
            q = Db.HoSo.Where(h => XH.DUOC_XET.Contains(h.TrangThai) && h.ThoiHanLoai != "VINH_VIEN");
            coLoc = new[] { "q", "hop", "phong", "loai", "nam_tu", "nam_den", "ra_soat", "thoi_han" }.Any(k => Get.Lay(k, "") != "");
            q = coLoc ? LocHoSo.Ap(Db, q, Get, null).Q : q.Where(h => false);
        }
        else q = XH.HetHan(Db, dot.NamXet);
        q = TrongPv(q.Where(h => !dangXet.Contains(h.Id)), PhamVi);
        if (dot.PhongId is { } ph) q = q.Where(h => h.PhongId == ph);
        if (dot.ChiNhanh is { } cn) q = TrongPv(q, cn.DsIdCuaChiNhanh(Db)); // chỉ hồ sơ của chính chi nhánh của đợt
        return Ve("xet_huy/them_ho_so.html", new()
        {
            ["dot"] = dot, ["tong"] = q.Count(), ["che_do"] = tim ? "tim" : "het_han", ["co_loc"] = coLoc, ["g"] = new YeuCauTrongMau(Request, Nd).GET, ["ds_ly_do"] = DongDanhMuc.CacLyDo.TatCa,
            ["ds"] = q.Include(h => h.DonVi).Include(h => h.Phong).Include(h => h.Hop).Include(h => h.ViTri).OrderBy(h => h.PhongId == null ? 1 : 0).ThenBy(h => h.Phong!.So).ThenBy(h => h.HoSoSo == null ? 1 : 0).ThenBy(h => h.HoSoSo).ThenBy(h => h.Id).Take(300).ToList(),
        });
    }

    /// <summary>Một bước của đợt; báo lỗi nghiệp vụ và quay lại chi tiết đợt.</summary>
    private IActionResult Buoc(long pk, ContentResult? chan, Func<DotXetHuy, string> viec)
    {
        if (chan is not null) return chan;
        var dot = LayDot(pk);
        var tb = "";
        if (Thu(() => tb = Db.TronVen(() => viec(dot)))) BaoXong(tb);
        return VeDot(pk);
    }

    [Trang("dot_xet_huy_bo_ra", ChiGui = true)]
    public IActionResult BoRa([FromRoute] long pk, [FromRoute] long dong_id) => Buoc(pk, KiemLap(), _ => { XH.BoRa(Db, pk, dong_id); return "Đã bỏ hồ sơ ra khỏi danh mục."; });
    [Trang("dot_xet_huy_trinh", ChiGui = true)]
    public IActionResult Trinh([FromRoute] long pk) => Buoc(pk, KiemLap(), _ => { XH.TrinhHoiDong(Db, pk); return "Đã trình. Ghi thông tin Hội đồng và kết quả họp."; });
    [Trang("dot_xet_huy_ket_qua_hop", ChiGui = true)]
    public IActionResult KetQuaHop([FromRoute] long pk) => Buoc(pk, KiemLap(), _ => { XH.GhiKetQuaHop(Db, pk); return "Đã ghi kết quả họp Hội đồng."; });
    [Trang("dot_xet_huy_dung", ChiGui = true)]
    public IActionResult Dung([FromRoute] long pk) => Buoc(pk, KiemLap(), _ => { XH.Dung(Db, pk, Post.Lay("ly_do", "")); return "Đã dừng đợt."; });

    [Trang("dot_xet_huy_hoi_dong", ChiGui = true)]
    public IActionResult HoiDongLuu([FromRoute] long pk) => Buoc(pk, KiemLap(), dot =>
    {
        if (dot.TrangThai != TT.HOI_DONG) throw new LoiNghiepVu("Đợt không ở bước Hội đồng xem xét.");
        var form = new BieuHoiDong(Db, Post, dot);
        if (!form.HopLe()) throw new LoiNghiepVu(form.Errors.Select(x => $"{form.Tim(x.Key)?.Label}: {string.Join(' ', x.Value)}"));
        form.Luu();
        return "Đã lưu thông tin Hội đồng.";
    });

    [Trang("dot_xet_huy_thanh_vien", ChiGui = true)]
    public IActionResult ThanhVienThem([FromRoute] long pk) => Buoc(pk, KiemLap(), dot =>
    {
        var form = new BieuThanhVien(Db, Post, dot);
        if (!form.HopLe()) throw new LoiNghiepVu(form.MoiLoi);
        var tv = form.DoiTuong;
        XH.ThemThanhVien(Db, pk, tv);
        return $"Đã thêm {tv}." + (tv.NguoiDung is { } u ? $" Tài khoản {u.Username} vào được mục Hội đồng xét hủy để cho ý kiến." : "");
    });

    [Trang("dot_xet_huy_thanh_vien_gan", ChiGui = true)]
    public IActionResult ThanhVienGan([FromRoute] long pk, [FromRoute] long tv_id) => Buoc(pk, KiemLap(), _ =>
    {
        var tv = XH.GanTaiKhoan(Db, pk, tv_id, ThamSo.So(Post.Lay("nguoi_dung", "")));
        return $"Đã gắn tài khoản {tv.NguoiDung!.Username} cho {tv.HoTen}.";
    });

    [Trang("dot_xet_huy_thanh_vien_bo", ChiGui = true)]
    public IActionResult ThanhVienBo([FromRoute] long pk, [FromRoute] long tv_id) => Buoc(pk, KiemLap(), _ => $"Đã bỏ {XH.BoThanhVien(Db, pk, tv_id).HoTen} (vẫn lưu trong nhật ký).");

    /// <summary>Ghi ý kiến Hội đồng và đề nghị giữ lại cho từng dòng (ghi chú M16, nội dung M18).</summary>
    [Trang("dot_xet_huy_y_kien", ChiGui = true)]
    public IActionResult YKienLuu([FromRoute] long pk) => Buoc(pk, KiemLap(), dot =>
    {
        if (dot.TrangThai != TT.HOI_DONG) throw new LoiNghiepVu("Chỉ ghi ý kiến khi Hội đồng đang xem xét.");
        var giu = KhoTrang.DsId(Post, int.MaxValue, "giu_lai").ToHashSet();
        var n = 0;
        foreach (var d in Dong(pk).ToList())
        {
            var moi = (giu.Contains(d.Id), Post.Lay($"y_kien_{d.Id}", "").Trim());
            if (moi == (d.GiuLai, d.YKienHoiDong)) continue;
            (d.GiuLai, d.YKienHoiDong) = moi;
            n++;
        }
        Db.SaveChanges();
        return $"Đã lưu ý kiến ({n} dòng thay đổi).";
    });

    [Trang("dot_xet_huy_tham_dinh", ChiGui = true)]
    public IActionResult ThamDinh([FromRoute] long pk) => Buoc(pk, KiemLap(), dot =>
    {
        if (dot.TrangThai != TT.DA_HOP) throw new LoiNghiepVu("Chỉ ghi thẩm định sau khi Hội đồng họp, trước khi có quyết định.");
        var s = Post.Lay("tham_dinh_so", "").Trim();
        dot.ThamDinhSo = s.Length > 200 ? s[..200] : s;
        Db.SaveChanges();
        return "Đã lưu văn bản thẩm định.";
    });

    [Trang("dot_xet_huy_quyet_dinh", ChiGui = true)]
    public IActionResult QuyetDinh([FromRoute] long pk) => Buoc(pk, KiemLap(), _ =>
    {
        var f = new BieuQuyetDinh(Post);
        if (!f.HopLe()) throw new LoiNghiepVu("Ghi đủ số, ngày quyết định và người ký.");
        XH.GhiQuyetDinh(Db, pk, f.Chu("so"), f.Ngay("ngay")!.Value, f.Chu("nguoi_ky"));
        return "Đã ghi quyết định hủy. Hồ sơ trong danh mục đã khóa, không cho mượn.";
    });

    [Trang("dot_xet_huy_ban_giao", ChiGui = true)]
    public IActionResult BanGiao([FromRoute] long pk) => Buoc(pk, KiemThucHien(), _ =>
    {
        var f = new BieuBanGiao(Post);
        if (!f.HopLe()) throw new LoiNghiepVu("Ghi đủ ngày bàn giao, bên giao, bên nhận.");
        XH.GhiBanGiao(Db, pk, f.Ngay("ngay")!.Value, f.Chu("ben_giao"), f.Chu("ben_nhan"));
        return "Đã ghi bàn giao tài liệu để hủy.";
    });

    [Trang("dot_xet_huy_da_huy", ChiGui = true)]
    public IActionResult DaHuy([FromRoute] long pk) => Buoc(pk, KiemThucHien(), _ =>
    {
        var f = new BieuDaHuy(Post);
        if (!f.HopLe()) throw new LoiNghiepVu("Ghi đủ ngày, nơi, phương pháp hủy và thành phần tham gia.");
        XH.GhiDaHuy(Db, pk, f.Ngay("ngay")!.Value, f.Chu("noi"), f.Chu("phuong_phap"), f.Chu("thanh_phan"));
        return "Đã ghi biên bản hủy. Hồ sơ chuyển trạng thái đã tiêu hủy; hồ sơ về việc hủy được lưu lại.";
    });

    /// <summary>Ai được tải từng loại tệp, ở bước nào.</summary>
    private static readonly Dictionary<string, (string Quyen, string[] Buoc)> TEP_BUOC = new()
    {
        [LT.M16] = (QX.LAP, [TT.LAP_DANH_MUC]), [LT.M17] = (QX.LAP, [TT.LAP_DANH_MUC]), [LT.QD_HOI_DONG] = (QX.LAP, [TT.HOI_DONG]), [LT.M18] = (QX.LAP, [TT.HOI_DONG]),
        [LT.DE_NGHI_THAM_DINH] = (QX.LAP, [TT.DA_HOP]), [LT.THAM_DINH] = (QX.LAP, [TT.DA_HOP]), [LT.M19] = (QX.LAP, [TT.DA_HOP]), [LT.M20] = (QX.THUC_HIEN, [TT.DA_QUYET_DINH]),
        [LT.M21] = (QX.THUC_HIEN, [TT.DA_BAN_GIAO]), [LT.KHAC] = (QX.LAP, [TT.LAP_DANH_MUC, TT.HOI_DONG, TT.DA_HOP, TT.DA_QUYET_DINH, TT.DA_BAN_GIAO, TT.HOAN_TAT]),
    };

    [Trang("dot_xet_huy_tep", ChiGui = true)]
    public IActionResult TepTaiLen([FromRoute] long pk)
    {
        if (KiemXemHuy() is { } r) return r;
        var dot = LayDot(pk);
        var form = new BieuTepHuy(Post);
        if (!form.HopLe())
        {
            BaoLoi(string.Join(' ', form.MoiLoi));
            return VeDot(pk);
        }
        var loai = form.Chu("loai");
        if (!CoQuyen(TEP_BUOC[loai].Quyen)) return TuChoi($"Không có quyền tải {loai}");
        if (!TEP_BUOC[loai].Buoc.Contains(dot.TrangThai))
        {
            BaoLoi("Không tải loại văn bản này ở bước hiện tại.");
            return VeDot(pk);
        }
        var f = form.Lay<IFormFile>("tep")!;
        Db.Add(new TepDot { DotId = pk, Loai = loai, Tep = TepLuu.Luu(f, "TepDot.Tep"), TenGoc = f.FileName.Length > 255 ? f.FileName[..255] : f.FileName, NguoiTaiId = Nd.Id });
        Db.SaveChanges();
        BaoXong("Đã lưu bản quét.");
        return VeDot(pk);
    }

    /// <summary>Văn bản thành viên Hội đồng được xem khi không có quyền xét hủy: đúng phần Hội đồng phải xem xét (QĐ 424 Đ17 k4).</summary>
    private static readonly string[] HOI_DONG_XEM = ["m16", "m17", "m18", "qd_hoi_dong"];

    /// <summary>Đợt để đọc một văn bản: theo quyền xét hủy trong phạm vi, hoặc theo tư cách thành viên Hội đồng của đợt. null: không được xem.</summary>
    private DotXetHuy? DotDoc(long pk, string vanBan)
    {
        if (XemDuoc && Db.XetHuyTrongPhamVi(Nd).Include(d => d.Phong).FirstOrDefault(d => d.Id == pk) is { } dot) return dot;
        if (HOI_DONG_XEM.Contains(vanBan.ToLowerInvariant()) && Db.ThanhVienHoiDong.ThamGia(Nd.Id).Any(t => t.DotId == pk)) return Db.DotXetHuy.Include(d => d.Phong).First(d => d.Id == pk);
        return XemDuoc ? throw new KhongTimThay() : null;
    }

    [Trang("dot_xet_huy_tep_xem")]
    public IActionResult TepXem([FromRoute] long pk, [FromRoute] long tep_id)
    {
        var t = Db.TepDot.FirstOrDefault(x => x.DotId == pk && x.Id == tep_id);
        if (DotDoc(pk, t?.Loai ?? "") is null) return TuChoi("Thiếu quyền xem xét hủy tài liệu");
        return t is null ? throw new KhongTimThay() : XemPdf(t.Tep, $"{t.Loai}_{pk}_{t.Id}.pdf");
    }

    [Trang("dot_xet_huy_in")]
    public IActionResult In([FromRoute] long pk, [FromRoute] string mau)
    {
        if (mau is not ("m16" or "m17" or "m18" or "m19" or "m20" or "m21")) throw new KhongTimThay();
        if (DotDoc(pk, mau) is not { } dot) return TuChoi("Thiếu quyền xem xét hủy tài liệu");
        var dong = Dong(pk).ToList();
        return Ve($"xet_huy/in_{mau}.html", new()
        {
            ["dot"] = dot, ["dong"] = dong, ["se_huy"] = dong.FindAll(d => !d.GiuLai), ["giu_lai"] = dong.FindAll(d => d.GiuLai), ["thanh_vien"] = ThanhVien(pk), ["ten_don_vi"] = Db.TenChiNhanh(),
            ["huong"] = mau == "m16" ? "landscape" : "portrait",
        });
    }

    // ---------------- Hội đồng xét hủy: thành viên tự xem danh mục, cho ý kiến (QĐ 424 Đ17 k4) ----------------

    /// <summary>Các đợt mà người đăng nhập là thành viên Hội đồng.</summary>
    [Trang("hoi_dong_xet_huy_ds")]
    public IActionResult HoiDongDs() => Ve("xet_huy/hoi_dong_ds.html", new() { ["ds"] = Db.ThanhVienHoiDong.ThamGia(Nd.Id).Include(t => t.Dot.ChiNhanh).Include(t => t.Dot.Phong).OrderByDescending(t => t.DotId).ToList() });

    /// <summary>Thành viên xem danh mục, cho ý kiến. Thành viên chưa có tài khoản: lưu trữ ghi theo phiếu ý kiến giấy.</summary>
    [Trang("hoi_dong_xet_huy_y_kien")]
    public IActionResult HoiDongYKien([FromRoute] long pk, [FromRoute] long tv_id)
    {
        var tv = Db.ThanhVienHoiDong.ThamGia(Nd.Id).FirstOrDefault(t => t.DotId == pk && t.Id == tv_id);
        var ghiThay = tv is null;
        if (tv is null)
        {
            if (!CoQuyen(QX.LAP)) return TuChoi("Không phải thành viên Hội đồng xét hủy của đợt này");
            LayDot(pk);
            tv = Lay(Db.ThanhVienHoiDong.Where(t => t.DotId == pk && t.Id == tv_id && t.ConHieuLuc && t.NguoiDungId == null));
        }
        var dot = Db.DotXetHuy.Include(d => d.Phong).Include(d => d.ChiNhanh).First(d => d.Id == pk);
        var giu = Db.YKienGiuLai.Where(y => y.ThanhVienId == tv_id && y.GiuLai).ToDictionary(y => y.DongId, y => y.LyDo);
        var chung = tv.YKienChung;
        if (LaGui)
        {
            giu = [];
            foreach (var i in KhoTrang.DsId(Post, int.MaxValue, "giu_lai")) giu[i] = Post.Lay($"ly_do_{i}", "").Trim();
            chung = Post.Lay("y_kien_chung", "");
            if (Thu(() => XH.GuiYKien(Db, pk, tv_id, Nd, giu, chung), ghiThay ? $"Đã ghi ý kiến của {tv.HoTen}." : "Đã gửi ý kiến của bạn.")) // sai thì hiện lại đúng những gì vừa nhập
                return ghiThay ? VeDot(pk) : Den(YeuCauTrongMau.DuongDanGoc(Request));
        }
        var dong = Dong(pk).ToList();
        foreach (var d in dong) (d.ToiGiu, d.ToiLyDo) = (giu.ContainsKey(d.Id), giu.GetValueOrDefault(d.Id, ""));
        var ds = ThanhVien(pk);
        return Ve("xet_huy/hoi_dong_y_kien.html", new()
        {
            ["dot"] = dot, ["tv"] = tv, ["dong"] = dong, ["mo"] = dot.TrangThai == TT.HOI_DONG, ["ghi_thay"] = ghiThay, ["y_kien_chung"] = chung, ["thanh_vien"] = ds, ["so_da_gui"] = ds.Count(t => t.GuiLuc is not null),
            ["can_tong_hop"] = XH.CanTongHop(dot, ds), ["la_thu_ky"] = !ghiThay && tv.VaiTro == ThanhVienHoiDong.CacVaiTro.THU_KY,
            ["ds_tep"] = Db.TepDot.Where(t => t.DotId == pk && (t.Loai == LT.M16 || t.Loai == LT.M17 || t.Loai == LT.QD_HOI_DONG || t.Loai == LT.M18)).ThuTuMacDinh().ToList(),
        });
    }

    /// <summary>Lưu trữ hoặc Thư ký Hội đồng tổng hợp ý kiến các thành viên vào biên bản M18.</summary>
    [Trang("hoi_dong_xet_huy_tong_hop", ChiGui = true)]
    public IActionResult HoiDongTongHop([FromRoute] long pk)
    {
        var thuKy = Db.ThanhVienHoiDong.ThamGia(Nd.Id).FirstOrDefault(t => t.DotId == pk && t.VaiTro == ThanhVienHoiDong.CacVaiTro.THU_KY);
        var luuTru = CoQuyen(QX.LAP) && Db.XetHuyTrongPhamVi(Nd).Any(d => d.Id == pk);
        if (!luuTru && thuKy is null) return TuChoi("Chỉ lưu trữ hoặc Thư ký Hội đồng tổng hợp ý kiến");
        var ngang = 0;
        if (Thu(() => ngang = XH.TongHopYKien(Db, pk), "Đã tổng hợp ý kiến vào danh mục và biên bản M18. In M18 để Hội đồng ký.") && ngang > 0)
            BaoChuY($"{ngang} hồ sơ có ý kiến ngang nhau, tạm để giữ lại. Hội đồng thảo luận, kết luận rồi lưu trữ sửa ở cột Ý kiến Hội đồng.");
        return luuTru ? VeDot(pk) : Chuyen("hoi_dong_xet_huy_y_kien", pk, thuKy!.Id);
    }
}
