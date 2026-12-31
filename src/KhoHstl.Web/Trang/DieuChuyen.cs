using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DC = KhoHstl.NghiepVu.DieuChuyen;
using L = KhoHstl.DuLieu.DotDieuChuyen.CacLoai;
using TT = KhoHstl.DuLieu.DotDieuChuyen.CacTrangThai;

namespace KhoHstl.Trang;

public sealed class BieuDieuChuyen : BieuMoHinh<DotDieuChuyen>
{
    public BieuDieuChuyen(KhoDb db, DuLieuGui? d, DotDieuChuyen dot, NguoiDung nd)
        : base(db, d, dot, ["loai", "truong_hop", "can_cu", "tu_don_vi", "den_don_vi", "tu_hop", "den_hop", "noi_nhan", "ghi_chu"])
    {
        ThayDoan("ghi_chu", 2);
        this["den_don_vi"].HelpText = "Chỉ dùng khi chuyển sang đơn vị khác.";
        this["tu_hop"].HelpText = "Chỉ dùng khi chuyển sang hộp ở kho khác.";
        this["noi_nhan"].HelpText = "Chỉ dùng khi chuyển ra kho, chi nhánh khác: ghi tên, địa chỉ nơi nhận.";
        var pv = db.PhamViHopNhat(nd, DC.LAP); // chỉ điều chuyển hồ sơ của đơn vị trong phạm vi mình
        O<OChon>("tu_don_vi").Nguon(db.DonVi.Where(x => pv == null || pv.Contains(x.Id)).OrderBy(x => x.Ma));
        O<OChon>("den_don_vi").Nguon(db.DonVi.Where(x => x.ConHieuLuc).OrderBy(x => x.Ma));
        O<OChon>("tu_hop").Nguon(db.Hop.Include(h => h.ViTri).Where(h => pv == null || pv.Contains(h.DonViId)).OrderBy(h => h.Ma));
        O<OChon>("den_hop").Nguon(db.Hop.Include(h => h.ViTri).Where(h => h.ConSuDung).OrderBy(h => h.Ma));
        GanLop();
    }

    protected override void SachChung()
    {
        var loai = Chu("loai");
        // Bỏ các ô không thuộc loại đã chọn để không lưu nhầm
        string[] bo = loai switch { L.DON_VI => ["tu_hop", "den_hop", "noi_nhan"], L.HOP => ["tu_don_vi", "den_don_vi", "noi_nhan"], L.NGOAI => ["den_don_vi", "tu_hop", "den_hop"], _ => [] };
        foreach (var t in bo) DaSach[t] = t == "noi_nhan" ? "" : null;
        // Mỗi chi nhánh là một khối riêng: chuyển trong chi nhánh thì nơi nhận phải cùng chi nhánh với nơi có hồ sơ.
        const string DUOI = "Chuyển sang chi nhánh khác thì chọn loại \"Ra kho, chi nhánh khác\".";
        if (loai == L.DON_VI && Lay<DonVi>("tu_don_vi") is { } a && Lay<DonVi>("den_don_vi") is { } b && a.ChiNhanh().Id != b.ChiNhanh().Id) ThemLoi("den_don_vi", "Đơn vị nhận thuộc chi nhánh khác. " + DUOI);
        if (loai == L.HOP && Lay<Hop>("tu_hop") is { } x && Lay<Hop>("den_hop") is { } y && x.DonVi.ChiNhanh().Id != y.DonVi.ChiNhanh().Id) ThemLoi("den_hop", "Hộp nhận thuộc chi nhánh khác. " + DUOI);
    }
}

public sealed class DieuChuyenTrang : TrangHoSoChung
{
    private ContentResult? KiemXemDot() => new[] { DC.LAP, DC.XAC_NHAN, XoaDuLieu.XOA_TAT_CA }.Any(CoQuyen) ? null : TuChoi("Thiếu quyền điều chuyển hồ sơ");
    private ContentResult? KiemLap() => CoQuyen(DC.LAP) ? null : TuChoi("Thiếu quyền lập đợt điều chuyển");
    private DotDieuChuyen LayDot(long pk) => Lay(Db.DieuChuyenTrongPhamVi(Nd).Include(d => d.TuDonVi).Include(d => d.DenDonVi).Include(d => d.TuHop).Include(d => d.DenHop).Include(d => d.NguoiLap).Include(d => d.NguoiXacNhan).Where(d => d.Id == pk));
    private List<DongDieuChuyen> Dong(long pk) => Db.DongDieuChuyen.Where(d => d.DotId == pk && d.ConTrongDot).Include(d => d.HoSo.Hop).Include(d => d.HoSo.ViTri).Include(d => d.HoSo.Phong).Include(d => d.HopCu).OrderBy(d => d.Id).ToList();
    private RedirectResult VeDot(long pk) => Chuyen("dieu_chuyen_chi_tiet", pk);

    [Trang("dieu_chuyen_ds")]
    public IActionResult Ds() => KiemXemDot() ?? Ve("dieu_chuyen/dot_ds.html", new()
    {
        ["ds"] = Db.DieuChuyenTrongPhamVi(Nd).Include(d => d.TuDonVi).Include(d => d.DenDonVi).Include(d => d.TuHop).Include(d => d.DenHop).ThuTuMacDinh().ToList(), ["lap"] = CoQuyen(DC.LAP),
    });

    [Trang("dieu_chuyen_them")]
    public IActionResult Them()
    {
        if (KiemLap() is { } r) return r;
        var form = new BieuDieuChuyen(Db, Gui, new DotDieuChuyen { NguoiLapId = Nd.Id }, Nd);
        if (!form.HopLe()) return Ve("dieu_chuyen/form.html", new() { ["form"] = form, ["tieu_de"] = "Lập đợt điều chuyển hồ sơ" });
        form.Luu();
        BaoXong("Đã lập đợt. Chọn hồ sơ điều chuyển.");
        return VeDot(form.DoiTuong.Id);
    }

    [Trang("dieu_chuyen_chi_tiet")]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        if (KiemXemDot() is { } r) return r;
        var dot = LayDot(pk);
        if (LaGui)
        {
            if (KiemLap() is { } t) return t;
            var n = 0;
            if (Thu(() => n = DC.ThemHoSo(Db, pk, Post.Lay("tat_ca", "") != "" ? null : KhoTrang.DsId(Post, int.MaxValue, "ho_so")))) BaoXong($"Đã thêm {n} hồ sơ.");
            return VeDot(pk);
        }
        var dangLap = dot.TrangThai == TT.NHAP;
        return Ve("dieu_chuyen/dot_chi_tiet.html", new()
        {
            ["dot"] = dot, ["dong"] = Dong(pk), ["lap"] = CoQuyen(DC.LAP), ["xac_nhan"] = CoQuyen(DC.XAC_NHAN) && Nd.Id != dot.NguoiLapId,
            ["ung_vien"] = dangLap ? DC.UngVien(Db, dot).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).ThuTuMacDinh().Take(300).ToList() : [], ["so_ung_vien"] = dangLap ? DC.UngVien(Db, dot).Count() : 0,
        });
    }

    /// <summary>Một bước của đợt: kiểm quyền, làm, báo kết quả, về trang đợt.</summary>
    private IActionResult Buoc(long pk, ContentResult? chan, Action viec, string xong)
    {
        if (chan is not null) return chan;
        Lay(Db.DieuChuyenTrongPhamVi(Nd).Where(d => d.Id == pk));
        Thu(viec, xong);
        return VeDot(pk);
    }

    [Trang("dieu_chuyen_bo_ra", ChiGui = true)]
    public IActionResult BoRa([FromRoute] long pk, [FromRoute] long dong_id) => Buoc(pk, KiemLap(), () => DC.BoRa(Db, pk, dong_id), "Đã bỏ hồ sơ ra khỏi đợt.");
    [Trang("dieu_chuyen_gui", ChiGui = true)]
    public IActionResult GuiDot([FromRoute] long pk) => Buoc(pk, KiemLap(), () => DC.Gui(Db, pk), "Đã gửi Lãnh đạo lưu trữ xác nhận.");
    [Trang("dieu_chuyen_huy", ChiGui = true)]
    public IActionResult Huy([FromRoute] long pk) => Buoc(pk, KiemLap(), () => DC.Huy(Db, pk, Post.Lay("ly_do", "")), "Đã hủy đợt.");

    [Trang("dieu_chuyen_xac_nhan", ChiGui = true)]
    public IActionResult XacNhan([FromRoute] long pk)
    {
        if (!CoQuyen(DC.XAC_NHAN)) return TuChoi("Thiếu quyền xác nhận điều chuyển");
        var dot = LayDot(pk);
        var dongY = Post.Lay("ket_qua") == "dong_y";
        Thu(() => DC.XacNhan(Db, pk, Nd, dongY, Post.Lay("ly_do", "")), dongY ? $"Đã điều chuyển hồ sơ sang {GiaTri.Chu(dot.Den)}." : "Đã trả lại người lập.");
        return VeDot(pk);
    }

    [Trang("dieu_chuyen_tep", ChiGui = true)]
    public IActionResult Tep([FromRoute] long pk) => Buoc(pk, KiemLap(), () =>
    {
        var f = Post.Tep("tep") ?? throw new LoiNghiepVu("Chọn tệp PDF.");
        try { KiemTep.Pdf(f); }
        catch (LoiO e) { throw new LoiNghiepVu(e.Loi); }
        Lay<DotDieuChuyen>(pk).BanQuet = TepLuu.Luu(f, "DotDieuChuyen.BanQuet");
        Db.SaveChanges();
    }, "Đã lưu bản quét.");

    [Trang("dieu_chuyen_tep_xem")]
    public IActionResult TepXem([FromRoute] long pk) => KiemXemDot() ?? XemPdf(LayDot(pk).BanQuet, $"dieu_chuyen_{pk}.pdf");

    [Trang("dieu_chuyen_bien_ban")]
    public IActionResult BienBan([FromRoute] long pk) => KiemXemDot() ?? (IActionResult)Ve("dieu_chuyen/bien_ban.html", new() { ["dot"] = LayDot(pk), ["dong"] = Dong(pk), ["ten_don_vi"] = Db.TenChiNhanh() });
}
