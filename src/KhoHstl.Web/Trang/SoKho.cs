using System.Globalization;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using TT = KhoHstl.DuLieu.SoRaVaoKho.CacTrangThai;

namespace KhoHstl.Trang;

// Sổ M09 (đăng ký ra vào kho, QT 2719 Điều 10) và M11 (bàn giao chìa khóa, Điều 9) nhập trên phần mềm. Dòng sổ chỉ ghi thêm;
// M09 được ghi bổ sung giờ ra một lần. Duyệt, xác nhận trên hệ thống là XÁC NHẬN ĐIỆN TỬ (ai, lúc nào, máy nào), KHÔNG phải chữ
// ký số. Bản in ghi thông tin duyệt kèm QR mở trang đối chiếu (phải đăng nhập), và vẫn chừa chỗ ký tay.

public sealed class BieuSoRaVao : BieuMoHinh<SoRaVaoKho>
{
    public BieuSoRaVao(KhoDb db, DuLieuGui? d, SoRaVaoKho o, IQueryable<ViTri> dsKho) : base(db, d, o, ["kho", "ngay", "gio_vao", "gio_ra", "muc_dich", "ho_ten", "ghi_chu"])
    {
        ThayNgay("ngay", "gio_vao", "gio_ra");
        O<OChon>("kho").Nguon(dsKho, NhanViTri.CoTen);
        this["gio_ra"].HelpText = "Để trống nếu chưa ra; ghi bổ sung một lần khi ra khỏi kho.";
        GanLop();
    }
}

public sealed class BieuSoChiaKhoa : BieuMoHinh<SoBanGiaoChiaKhoa>
{
    public BieuSoChiaKhoa(KhoDb db, DuLieuGui? d, SoBanGiaoChiaKhoa o, IQueryable<ViTri> dsKho)
        : base(db, d, o, ["kho", "thoi_gian", "loai", "ly_do", "nguoi_quan_ly_kho", "nguoi_giu_du_phong", "dia_chi_gui", "ghi_chu", "nguoi_nhan"])
    {
        ThayNgay("thoi_gian");
        O<OChon>("kho").Nguon(dsKho, NhanViTri.CoTen);
        O<OChon>("nguoi_nhan").Nguon(db.NguoiDung.Where(u => u.IsActive).OrderBy(u => u.HoTen));
        GanLop();
    }
}

public sealed class SoKhoTrang : TrangWeb
{
    private const string GHI = QH.NHAP_KHO; // người quản lý kho
    private const string DUYET = "kho.duyet_ra_vao"; // lãnh đạo duyệt M09

    private IQueryable<ViTri> DsKho(string quyen) => Db.ViTriTrongPhamVi(Nd, quyen).Where(v => v.Loai == ViTri.CacLoai.KHO).OrderBy(v => v.Ma);
    private string DuongDayDu => YeuCauTrongMau.DuongDanGoc(Request) + Request.QueryString.Value;

    private IActionResult So<T>(IQueryable<T> q, string mau, string tieuDe, Func<BieuMoHinh<T>> taoBieu, Func<T, string> moTa, Action<T, AnToan> ganQr, Func<T, Guid> ma) where T : class, IThucThe
    {
        var (kho, duocGhi, inSo) = (Get.Lay("kho", ""), CoQuyen(GHI), Get.Lay("in") == "1");
        BieuMoHinh<T>? form = null;
        if (duocGhi)
        {
            form = taoBieu();
            if (kho != "") form.DatKhoiTao("kho", kho);
            if (form.HopLe())
            {
                var o = form.Luu();
                Ghi(HD.TAO, "kho." + typeof(T).Name, GiaTri.Lay(o, "pk", out _), $"Ghi {mau}: {moTa(o)}", sau: new Tui { ["dong"] = moTa(o) });
                BaoXong("Đã ghi vào sổ.");
                return Den(DuongDayDu);
            }
        }
        object ds;
        if (inSo)
        {
            var het = q.Take(2000).ToList();
            foreach (var o in het) ganQr(o, MaQr.Svg($"{Request.Scheme}://{Request.Host}{Url_("so_kho_xac_minh", ma(o))}", 2));
            ds = het;
        }
        else ds = new TrangDs<T>(q.Reverse(), 50, Get.Lay("trang"));
        return Ve($"kho/so_{mau.ToLowerInvariant()}{(inSo ? "_in" : "")}.html", new()
        {
            ["trang"] = ds, ["ds"] = ds, ["form"] = form, ["ds_kho"] = DsKho(QuanLyKho.XEM).ToList(), ["kho"] = kho, ["tieu_de"] = tieuDe, ["mau"] = mau,
            ["duoc_ghi"] = duocGhi, ["duoc_duyet"] = CoQuyen(DUYET), ["ten_don_vi"] = inSo ? Db.TenChiNhanh() : "",
        });
    }

    private long? LocKho => long.TryParse(Get.Lay("kho", ""), NumberStyles.None, CultureInfo.InvariantCulture, out var k) ? k : null;
    private static string Ngay(DateOnly d) => d.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);
    private static string GioPhut(TimeOnly d) => d.ToString("HH':'mm", CultureInfo.InvariantCulture);

    [Trang("so_ra_vao"), Quyen(QuanLyKho.XEM)]
    public IActionResult SoRaVao()
    {
        var ds = DsKho(QuanLyKho.XEM);
        var q = Db.SoRaVaoKho.Include(o => o.Kho).Include(o => o.NguoiGhi).Where(o => ds.Any(k => k.Id == o.KhoId));
        if (LocKho is { } id) q = q.Where(o => o.KhoId == id);
        if (Get.Lay("cho_duyet") == "1") q = q.Where(o => o.TrangThai == TT.CHO_DUYET);
        return So(q.ThuTuMacDinh(), "M09", "Sổ đăng ký ra vào kho", () => new BieuSoRaVao(Db, Gui, new() { NguoiGhiId = Nd.Id }, DsKho(GHI)),
            o => $"{o.Kho.Ma} {Ngay(o.Ngay)} {GioPhut(o.GioVao)} {o.HoTen}: {o.MucDich}", (o, qr) => o.Qr = qr, o => o.MaXacMinh);
    }

    [Trang("so_chia_khoa"), Quyen(QuanLyKho.XEM)]
    public IActionResult SoChiaKhoa()
    {
        var ds = DsKho(QuanLyKho.XEM);
        var q = Db.SoBanGiaoChiaKhoa.Include(o => o.Kho).Include(o => o.NguoiGhi).Where(o => ds.Any(k => k.Id == o.KhoId));
        if (LocKho is { } id) q = q.Where(o => o.KhoId == id);
        return So(q.ThuTuMacDinh(), "M11", "Sổ bàn giao chìa khóa", () => new BieuSoChiaKhoa(Db, Gui, new() { NguoiGhiId = Nd.Id }, DsKho(GHI)),
            o => $"{o.Kho.Ma} {Gio.DiaPhuong(o.ThoiGian).ToString("dd'/'MM'/'yyyy HH':'mm", CultureInfo.InvariantCulture)} {o.LoaiHienThi}: {o.LyDo}", (o, qr) => o.Qr = qr, o => o.MaXacMinh);
    }

    private RedirectResult Tiep(string macDinh)
    {
        var t = Post.Lay("tiep", "");
        return t.StartsWith('/') && !t.StartsWith("//") && !t.StartsWith("/\\") ? Den(t) : Chuyen(macDinh);
    }

    /// <summary>Khóa dòng M09 thuộc kho trong phạm vi quyền này.</summary>
    private SoRaVaoKho KhoaM09(long pk, string quyen)
    {
        var ds = DsKho(quyen);
        if (!Db.SoRaVaoKho.Any(o => o.Id == pk && ds.Any(k => k.Id == o.KhoId))) throw new KhongTimThay();
        return Db.KhoaMot<SoRaVaoKho>(pk)!;
    }

    /// <summary>Lãnh đạo duyệt hoặc từ chối một dòng M09. Người ghi sổ không tự duyệt dòng của mình.</summary>
    [Trang("so_ra_vao_duyet", ChiGui = true), Quyen(DUYET)]
    public IActionResult Duyet([FromRoute] long pk)
    {
        var tuChoi = Post.Lay("ket_qua") == "tu_choi";
        var lyDo = Post.Lay("ly_do", "").Trim();
        if (lyDo.Length > 500) lyDo = lyDo[..500];
        var o = KhoaM09(pk, DUYET);
        var loi = o.TrangThai != TT.CHO_DUYET ? "Dòng này đã được xử lý." : o.NguoiGhiId == Nd.Id ? "Không tự duyệt dòng sổ do chính mình ghi."
            : tuChoi && lyDo == "" ? "Từ chối phải ghi lý do." : null;
        if (loi is not null)
        {
            BaoLoi(loi);
            return Tiep("so_ra_vao");
        }
        var ten = string.Join(", ", new[] { Nd.HoTen is { Length: > 0 } t ? t : Nd.Username, Nd.ChucVu }.Where(x => x.Length > 0));
        var truoc = o.TrangThai;
        (o.TrangThai, o.NguoiDuyetId, o.LanhDaoDuyet, o.ThoiDiemDuyet, o.LyDoTuChoi) =
            (tuChoi ? TT.TU_CHOI : TT.DA_DUYET, Nd.Id, ten.Length > 300 ? ten[..300] : ten, Gio.BayGio(), tuChoi ? lyDo : "");
        Db.SaveChanges();
        Ghi(HD.SUA, "kho.SoRaVaoKho", pk, $"{(tuChoi ? $"Từ chối ({lyDo})" : "Duyệt")} M09 dòng {pk}: {o.HoTen}", new Tui { ["trang_thai"] = truoc }, new Tui { ["trang_thai"] = o.TrangThai, ["nguoi_duyet"] = ten });
        BaoXong(tuChoi ? "Đã từ chối." : "Đã duyệt.");
        return Tiep("so_ra_vao");
    }

    /// <summary>Bên nhận chìa khóa (tài khoản được chỉ định khi ghi sổ) xác nhận đã nhận.</summary>
    [Trang("so_chia_khoa_xac_nhan", ChiGui = true), Quyen(QuanLyKho.XEM)]
    public IActionResult XacNhan([FromRoute] long pk)
    {
        var o = Db.KhoaMot<SoBanGiaoChiaKhoa>(pk);
        if (o is null || o.NguoiNhanId != Nd.Id) throw new KhongTimThay();
        if (o.ThoiDiemXacNhan is not null)
        {
            BaoLoi("Đã xác nhận trước đó.");
            return Tiep("so_chia_khoa");
        }
        o.ThoiDiemXacNhan = Gio.BayGio();
        Db.SaveChanges();
        Ghi(HD.SUA, "kho.SoBanGiaoChiaKhoa", pk, $"Bên nhận xác nhận M11 dòng {pk}", new Tui { ["xac_nhan"] = null }, new Tui { ["xac_nhan"] = true });
        BaoXong("Đã xác nhận nhận chìa khóa.");
        return Tiep("so_chia_khoa");
    }

    /// <summary>Trang đối chiếu khi quét QR trên bản in: hiện dòng sổ đúng như đang lưu trên hệ thống.</summary>
    [Trang("so_kho_xac_minh"), Quyen(QuanLyKho.XEM)]
    public IActionResult XacMinh([FromRoute] Guid ma)
    {
        var m09 = Db.SoRaVaoKho.FirstOrDefault(o => o.MaXacMinh == ma);
        var m11 = m09 is null ? Db.SoBanGiaoChiaKhoa.FirstOrDefault(o => o.MaXacMinh == ma) : null;
        var kho = m09?.KhoId ?? m11?.KhoId;
        return kho is null || !DsKho(QuanLyKho.XEM).Any(k => k.Id == kho) ? Ve("kho/so_xac_minh.html", new() { ["o"] = null }, 404)
            : Ve("kho/so_xac_minh.html", new() { ["o"] = (object?)m09 ?? m11, ["m09"] = m09 is not null });
    }

    [Trang("so_ra_vao_gio_ra", ChiGui = true), Quyen(GHI)]
    public IActionResult GioRa([FromRoute] long pk)
    {
        var o = KhoaM09(pk, GHI);
        try
        {
            if (o.GioRa is not null) throw new LoiNghiepVu("Dòng này đã có giờ ra, không sửa được.");
            if (!TimeOnly.TryParseExact(Post.Lay("gio_ra", ""), ["H:m", "H:m:s"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var gio)) throw new LoiNghiepVu("Nhập giờ ra.");
            if (gio < o.GioVao) throw new LoiNghiepVu("Giờ ra trước giờ vào.");
            o.GioRa = gio;
            Db.SaveChanges();
            Ghi(HD.SUA, "kho.SoRaVaoKho", pk, $"Ghi giờ ra M09 dòng {pk}: {GioPhut(gio)}", new Tui { ["gio_ra"] = null }, new Tui { ["gio_ra"] = GioPhut(gio) });
            BaoXong("Đã ghi giờ ra.");
        }
        catch (LoiNghiepVu e) { BaoLoi(e.Message); }
        return Tiep("so_ra_vao");
    }
}
