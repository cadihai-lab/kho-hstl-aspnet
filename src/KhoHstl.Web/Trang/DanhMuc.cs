using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DM = KhoHstl.NghiepVu.DanhMuc;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;

namespace KhoHstl.Trang;

public static class KiemTep
{
    /// <summary>Chỉ nhận PDF thật (kiểm tra chữ ký tệp), giới hạn dung lượng. Dùng chung cho các bản quét.</summary>
    public static object? Pdf(object? v)
    {
        if (v is not IFormFile f) return v;
        if (!f.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) throw new LoiO("Chỉ nhận tệp PDF.");
        Span<byte> dau = stackalloc byte[5];
        using (var s = f.OpenReadStream()) if (s.ReadAtLeast(dau, 5, false) < 5 || !dau.SequenceEqual("%PDF-"u8)) throw new LoiO("Tệp không phải PDF hợp lệ.");
        return DungLuong(f);
    }

    public static object? DungLuong(object? v) =>
        v is IFormFile f && f.Length > CauHinh.Chung.TepToiDaByte ? throw new LoiO($"Tệp quá {CauHinh.Chung.TEP_TAI_LEN_TOI_DA_MB} MB.") : v;
}

public class BieuBangDanhMuc : BieuMoHinh<BangDanhMuc>
{
    public BieuBangDanhMuc(KhoDb db, DuLieuGui? d, BangDanhMuc b, bool suaDoi = false) : base(db, d, b, ["so_quyet_dinh", "ngay_quyet_dinh", "nguoi_ky", "hieu_luc_tu", "trich_yeu", "thay_the", "tep_quyet_dinh"])
    {
        ThayNgay("ngay_quyet_dinh", "hieu_luc_tu");
        var id = b.Id;
        O<OChon>("thay_the").Nguon(db.BangDanhMuc.Where(x => x.TrangThai != BangDanhMuc.CacTrangThai.NHAP && x.Id != id).ThuTuMacDinh());
        O<OChon>("thay_the").NhanTrong = "(không thay thế danh mục nào)";
        this["tep_quyet_dinh"].Attrs["accept"] = "application/pdf";
        if (suaDoi) Bo("thay_the"); // danh mục bị thay thế là danh mục đang sửa nên không hỏi
        GanLop();
    }

    protected override object? SachO(string ten, object? v) => ten switch
    {
        "so_quyet_dinh" => DM.GonTrang((string)v!),
        "tep_quyet_dinh" => KiemTep.Pdf(v),
        _ => v,
    };

    protected override void SachChung()
    {
        if (Lay<DateOnly?>("ngay_quyet_dinh") is { } qd && Lay<DateOnly?>("hieu_luc_tu") is { } hl && hl < qd) ThemLoi("hieu_luc_tu", "Ngày hiệu lực không được trước ngày quyết định.");
    }
}

public sealed class BieuNhapTep : Bieu
{
    public BieuNhapTep(DuLieuGui? d, string nhan, string goiY) : base(d)
    {
        Them("tep", OTep.Tao(nhan, goiY: goiY));
        GanLop();
    }
    protected override object? SachO(string ten, object? v) => KiemTep.DungLuong(v);
}

/// <summary>Một dòng danh mục, thời hạn gõ một ô đúng như văn bản (cùng cách đọc với nhập tệp).</summary>
public sealed class BieuLoaiHoSo : BieuMoHinh<LoaiHoSo>
{
    public BieuLoaiHoSo(KhoDb db, DuLieuGui? d, LoaiHoSo r) : base(db, d, r, ["nhom", "ma", "ten", "thoi_han_nguyen_van", "ghi_chu"])
    {
        var bang = r.BangId;
        this["nhom"].Label = "Nhóm";
        O<OChon>("nhom").Nguon(db.NhomHoSo.Where(n => n.BangId == bang).OrderBy(n => n.ThuTu));
        this["nhom"].Required = false;
        ThayDoan("ten", 3);
        this["thoi_han_nguyen_van"].Label = "Thời hạn bảo quản";
        this["thoi_han_nguyen_van"].HelpText = "Chép đúng văn bản: \"Vĩnh viễn\" hoặc \"10 năm\".";
        Them("nhom_moi", OChu.Tao("Hoặc nhóm mới", 300, false, "Chỉ gõ khi văn bản thêm nhóm chưa có; khi đó bỏ qua ô Nhóm ở trên."));
        Them("stt", OSo.Tao("STT", false, "Bỏ trống: xếp cuối nhóm. Trùng STT có sẵn: chèn vào đó, các dòng sau dồn xuống.", 1, 9999));
        DatKhoiTao("stt", LaMoi ? null : r.Stt);
        Them("ghi_khac", OCheck.Tao("Văn bản ghi thời hạn khác, không phải \"Vĩnh viễn\" hoặc \"N năm\""));
        DatKhoiTao("ghi_khac", r.LoaiThoiHan == K.KHAC);
        SapXep("nhom", "nhom_moi", "ma", "ten", "thoi_han_nguyen_van", "ghi_khac", "stt", "ghi_chu");
        GanLop();
    }

    public int? Stt => (int?)Lay<long?>("stt");

    protected override object? SachO(string ten, object? v)
    {
        if (ten != "ma") return v;
        var ma = DM.GonTrang((string)v!);
        var (bang, id) = (DoiTuong.BangId, DoiTuong.Id);
        return Db.LoaiHoSo.Any(r => r.BangId == bang && r.Id != id && r.Ma == ma) ? throw new LoiO($"Số và ký hiệu {ma} đã có trong danh mục.") : ma;
    }

    protected override void SachChung()
    {
        if (Lay<object?>("nhom") is null && Chu("nhom_moi") == "" && !CoLoi("nhom")) ThemLoi("nhom", "Chọn nhóm hoặc gõ tên nhóm mới.");
        // Đổi nhóm mà không gõ lại STT: xếp cuối nhóm mới, không để dòng nằm lẫn trong nhóm cũ.
        if (!LaMoi && !DaDoi("stt") && (DaDoi("nhom") || DaDoi("nhom_moi"))) CleanedData["stt"] = null;
        const string o = "thoi_han_nguyen_van";
        if (!LaMoi && !DaDoi(o)) return; // không đụng tới thời hạn: giữ nguyên cách phân loại đã có
        var (loai, nam) = DM.PhanTichThoiHan(Chu(o));
        var (lo, hi) = (CauHinh.Chung.THOI_HAN_NAM_TOI_THIEU, CauHinh.Chung.THOI_HAN_NAM_TOI_DA);
        if (loai == K.SO_NAM && (nam < lo || nam > hi))
        {
            ThemLoi(o, $"Thời hạn phải từ {lo} đến {hi} năm (QĐ 424 Điều 9).");
            (loai, nam) = (K.KHAC, null);
        }
        else if (loai == K.KHAC && Chu(o) != "" && !Co("ghi_khac")) ThemLoi(o, "Ghi \"Vĩnh viễn\" hoặc \"N năm\". Nếu văn bản ghi khác, đánh dấu ô bên dưới.");
        (DoiTuong.LoaiThoiHan, DoiTuong.SoNam) = (loai, nam);
    }
}

public sealed class DanhMucTrang : TrangWeb
{
    private const string DA_BAN_HANH = "Danh mục đã ban hành, không sửa được. Hãy lập bản sửa đổi, bổ sung.";
    private static string Gop(LoiNghiepVu e) => e.Message;

    [Trang("danh_muc_ds"), Quyen(DM.XEM)]
    public IActionResult Ds()
    {
        var dem = Db.LoaiHoSo.GroupBy(r => r.BangId).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var ds = Db.BangDanhMuc.ThuTuMacDinh().ToList();
        foreach (var b in ds) b.SoDong = dem.GetValueOrDefault(b.Id);
        return Ve("danh_muc/bang_ds.html", new() { ["ds"] = ds });
    }

    [Trang("danh_muc_chi_tiet"), Quyen(DM.XEM)]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        var bang = Lay<BangDanhMuc>(pk);
        var q = Db.LoaiHoSo.Include(r => r.Nhom).Where(r => r.BangId == pk);
        var tk = LayGet("q");
        if (tk != "") { var h = tk.ToUpperInvariant(); q = q.Where(r => r.Ma.ToUpper().Contains(h) || r.Ten.ToUpper().Contains(h)); }
        var loc = Get.Lay("thoi_han", "");
        if (K.TatCa.Co(loc)) q = q.Where(r => r.LoaiThoiHan == loc);
        var (quanLy, nhap) = (CoQuyen(DM.QUAN_LY), bang.SuaDuoc);
        return Ve("danh_muc/bang_chi_tiet.html", new()
        {
            ["bang"] = bang, ["ds"] = q.OrderBy(r => r.Stt).ToList(), ["tu_khoa"] = tk, ["loc"] = loc, ["loai_thoi_han"] = K.TatCa,
            ["co_quyen_sua"] = quanLy && nhap, ["co_quyen_sua_doi"] = quanLy && bang.TrangThai == BangDanhMuc.CacTrangThai.HIEU_LUC,
            ["tu_ghi_nhan"] = DM.LaNguoiNhap(bang, Nd), ["duoc_tu_ghi_nhan"] = CoQuyen(DM.TU_GHI_NHAN),
            ["dau_van"] = nhap ? DM.DauVan(Db, bang) : "", ["so_sanh"] = DM.SoSanh(Db, bang), ["chua_den_ngay"] = bang.HieuLucTu > Gio.HomNay(),
            ["co_quyen_ghi_nhan"] = CoQuyen(DM.GHI_NHAN) && nhap,
            ["thong_ke"] = Db.LoaiHoSo.Where(r => r.BangId == pk).GroupBy(r => r.LoaiThoiHan).Select(g => new { g.Key, N = g.Count() }).ToList()
                .OrderByDescending(x => x.Key, StringComparer.Ordinal).Select(x => new Tui { ["loai_thoi_han"] = x.Key, ["n"] = x.N }).ToList(),
        });
    }

    [Trang("danh_muc_them"), Quyen(DM.QUAN_LY)]
    public IActionResult ThemBang()
    {
        var form = new BieuBangDanhMuc(Db, Gui, new());
        if (!form.HopLe()) return Ve("danh_muc/bang_form.html", new() { ["form"] = form, ["tieu_de"] = "Thêm danh mục (theo quyết định)" });
        form.DoiTuong.NguoiTaoId = Nd.Id;
        var b = form.Luu();
        BaoXong("Đã tạo bản nháp. Bước tiếp theo: nhập tệp danh mục.");
        return Chuyen("danh_muc_nhap_tep", b.Id);
    }

    [Trang("danh_muc_sua"), Quyen(DM.QUAN_LY)]
    public IActionResult Sua([FromRoute] long pk)
    {
        var bang = LaGui ? Db.KhoaMot<BangDanhMuc>(pk) ?? throw new KhongTimThay() : Lay<BangDanhMuc>(pk);
        if (!bang.SuaDuoc)
        {
            BaoLoi("Danh mục đã ban hành, không sửa được.");
            return Chuyen("danh_muc_chi_tiet", pk);
        }
        var tieuDe = $"Sửa {bang}";
        var form = new BieuBangDanhMuc(Db, Gui, bang);
        if (!form.HopLe()) return Ve("danh_muc/bang_form.html", new() { ["form"] = form, ["tieu_de"] = tieuDe });
        form.Luu();
        DM.GhiNguoiSua(Db, bang, Nd);
        BaoXong("Đã lưu.");
        return Chuyen("danh_muc_chi_tiet", pk);
    }

    [Trang("danh_muc_nhap_tep"), Quyen(DM.QUAN_LY)]
    public IActionResult NhapTep([FromRoute] long pk)
    {
        var bang = Lay<BangDanhMuc>(pk);
        if (!bang.SuaDuoc)
        {
            BaoLoi("Danh mục đã ban hành, không nhập lại được.");
            return Chuyen("danh_muc_chi_tiet", pk);
        }
        var form = new BieuNhapTep(Gui, "Tệp danh mục (.xlsx hoặc .csv)", "Dòng đầu là tiêu đề cột: stt, ma, nhom, ten, thoi_han, ghi_chu (tùy chọn).");
        List<string> loi = [];
        if (form.HopLe())
        {
            var tep = form.Lay<IFormFile>("tep")!;
            List<DM.Dong> ds = [];
            try { (ds, loi) = DM.DocTep(tep); }
            catch (LoiNghiepVu e) { loi = [e.Message]; }
            if (loi.Count == 0)
            {
                BaoXong($"Đã nhập {DM.NhapVaoBang(Db, bang, ds, Nd, tep.FileName)} dòng. Hãy đối chiếu với bản giấy trước khi ghi nhận ban hành.");
                return Chuyen("danh_muc_chi_tiet", pk);
            }
        }
        return Ve("danh_muc/nhap_tep.html", new() { ["form"] = form, ["bang"] = bang, ["loi"] = loi });
    }

    [Trang("danh_muc_tep_mau"), Quyen(DM.QUAN_LY)]
    public IActionResult TepMau() => TaiVe(DM.TepMau(), BangExcel.LOAI, "mau_danh_muc_ho_so.xlsx");

    /// <summary>Có văn bản sửa đổi, bổ sung: chép danh mục đang hiệu lực sang bản nháp rồi sửa tay từng dòng.</summary>
    [Trang("danh_muc_sua_doi"), Quyen(DM.QUAN_LY)]
    public IActionResult SuaDoi([FromRoute] long pk)
    {
        var goc = Lay<BangDanhMuc>(pk);
        if (goc.TrangThai != BangDanhMuc.CacTrangThai.HIEU_LUC)
        {
            BaoLoi("Chỉ lập bản sửa đổi từ danh mục đang hiệu lực.");
            return Chuyen("danh_muc_chi_tiet", pk);
        }
        var form = new BieuBangDanhMuc(Db, Gui, new(), true);
        if (!form.HopLe()) return Ve("danh_muc/bang_form.html", new() { ["form"] = form, ["goc"] = goc, ["tieu_de"] = $"Lập bản sửa đổi, bổ sung QĐ {goc.SoQuyetDinh}" });
        BangDanhMuc bang;
        try { bang = DM.LapBanSuaDoi(Db, goc, form.GanTep(), Nd); }
        catch (LoiNghiepVu e)
        {
            BaoLoi(Gop(e));
            return Chuyen("danh_muc_chi_tiet", pk);
        }
        BaoXong($"Đã chép {Db.LoaiHoSo.Count(r => r.BangId == bang.Id)} dòng sang bản nháp. Hãy thêm, sửa hoặc bỏ những dòng văn bản mới thay đổi.");
        return Chuyen("danh_muc_chi_tiet", bang.Id);
    }

    private IActionResult BieuDong(LoaiHoSo r, BangDanhMuc bang, string tieuDe, bool laMoi)
    {
        if (!bang.SuaDuoc)
        {
            BaoLoi(DA_BAN_HANH);
            return Chuyen("danh_muc_chi_tiet", bang.Id);
        }
        var form = new BieuLoaiHoSo(Db, Gui, r);
        if (form.HopLe())
        {
            try
            {
                DM.LuuDong(Db, r, form.Stt, Nd, form.Chu("nhom_moi"));
                BaoXong($"Đã {(laMoi ? "thêm" : "sửa")} dòng {r.Ma}.");
                return laMoi && Post.Co("them_tiep") || Post.Co("them_tiep") ? Chuyen("danh_muc_loai_them", bang.Id) : Chuyen("danh_muc_chi_tiet", bang.Id);
            }
            catch (LoiNghiepVu e) { form.ThemLoi(null, Gop(e)); }
        }
        return Ve("danh_muc/loai_form.html", new() { ["form"] = form, ["bang"] = bang, ["la_moi"] = laMoi, ["tieu_de"] = tieuDe });
    }

    [Trang("danh_muc_loai_them"), Quyen(DM.QUAN_LY)]
    public IActionResult LoaiThem([FromRoute] long pk) => BieuDong(new() { BangId = pk }, Lay<BangDanhMuc>(pk), "Thêm dòng", true);

    [Trang("danh_muc_loai_sua"), Quyen(DM.QUAN_LY)]
    public IActionResult LoaiSua([FromRoute] long pk)
    {
        var r = Lay<LoaiHoSo>(pk);
        return BieuDong(r, r.Bang, $"Sửa dòng {r.Ma}", false);
    }

    private sealed class BieuNhom : BieuMoHinh<NhomHoSo>
    {
        public BieuNhom(KhoDb db, DuLieuGui? d, NhomHoSo n) : base(db, d, n, ["ten"]) => GanLop();
    }

    [Trang("danh_muc_nhom_sua"), Quyen(DM.QUAN_LY)]
    public IActionResult NhomSua([FromRoute] long pk)
    {
        var nhom = Lay<NhomHoSo>(pk);
        var bang = nhom.Bang;
        if (!bang.SuaDuoc)
        {
            BaoLoi(DA_BAN_HANH);
            return Chuyen("danh_muc_chi_tiet", bang.Id);
        }
        var form = new BieuNhom(Db, Gui, nhom);
        if (form.HopLe())
        {
            try
            {
                DM.DoiTenNhom(Db, pk, form.Chu("ten"), Nd);
                BaoXong("Đã đổi tên nhóm.");
                return Chuyen("danh_muc_chi_tiet", bang.Id);
            }
            catch (LoiNghiepVu e) { form.ThemLoi(null, Gop(e)); }
        }
        return Ve("danh_muc/loai_form.html", new() { ["form"] = form, ["bang"] = bang, ["tieu_de"] = "Đổi tên nhóm" });
    }

    [Trang("danh_muc_loai_bo", ChiGui = true), Quyen(DM.QUAN_LY)]
    public IActionResult LoaiBo([FromRoute] long pk)
    {
        var r = Lay<LoaiHoSo>(pk);
        var bangId = r.BangId;
        try
        {
            DM.BoDong(Db, r, Nd);
            BaoXong($"Đã bỏ dòng {r.Ma} khỏi bản nháp.");
        }
        catch (LoiNghiepVu e) { BaoLoi(Gop(e)); }
        return Chuyen("danh_muc_chi_tiet", bangId);
    }

    [Trang("danh_muc_ghi_nhan", ChiGui = true), Quyen(DM.GHI_NHAN)]
    public IActionResult GhiNhan([FromRoute] long pk)
    {
        var bang = Lay<BangDanhMuc>(pk);
        if (Post.Lay("da_doi_chieu") != "1") BaoLoi("Cần xác nhận đã đối chiếu với quyết định bản giấy.");
        else
            try
            {
                DM.GhiNhanBanHanh(Db, bang, Nd, Post.Lay("dau_van", ""));
                BaoXong("Đã ghi nhận ban hành. Danh mục đã khóa, không sửa được nữa.");
            }
            catch (LoiNghiepVu e) { BaoLoi(Gop(e)); }
        return Chuyen("danh_muc_chi_tiet", pk);
    }

    [Trang("danh_muc_xuat_csv"), Quyen(DM.XEM)]
    public IActionResult XuatCsv([FromRoute] long pk)
    {
        Lay<BangDanhMuc>(pk);
        var ds = Db.LoaiHoSo.AsNoTracking().Include(r => r.Nhom).Where(r => r.BangId == pk).OrderBy(r => r.Stt).ToList();
        var nd = BangExcel.GhiCsv(ds.Select(r => new object?[] { r.Stt, r.Ma, r.Nhom.Ten, r.Ten, r.ThoiHanNguyenVan, r.GhiChu }).Prepend(["stt", "ma", "nhom", "ten", "thoi_han", "ghi_chu"]));
        return TaiVe(System.Text.Encoding.UTF8.GetBytes(nd), "text/csv; charset=utf-8", $"danh_muc_{pk}.csv");
    }

    [Trang("danh_muc_tep"), Quyen(DM.XEM)]
    public IActionResult Tep([FromRoute] long pk) =>
        TepLuu.Doc(Lay<BangDanhMuc>(pk).TepQuyetDinh) is { } nd ? MoXem(nd, "application/pdf", $"QD_{pk}.pdf") : throw new KhongTimThay();
}
