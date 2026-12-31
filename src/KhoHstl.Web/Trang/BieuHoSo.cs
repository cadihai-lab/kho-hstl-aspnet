using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using Microsoft.EntityFrameworkCore;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;

namespace KhoHstl.Trang;

internal static class OHoSo
{
    public const string THOI_GIAN = "15/03/2024, 03/2024 hoặc 2024";
    public static string NhanLoai(LoaiHoSo l) => $"{l.Ma} · {l.Ten} ({l.ThoiHanHienThi})";
    public static IQueryable<LoaiHoSo> LoaiDangDung(KhoDb db) => db.LoaiHieuLuc().OrderBy(l => l.Stt);
    public static OChon Loai(KhoDb db) => OChon.TuBang("Loại hồ sơ theo danh mục", LoaiDangDung(db), NhanLoai);

    /// <summary>Kiểm tra riêng của ô thời gian hồ sơ (để trống thì bỏ qua).</summary>
    public static object? ThoiGian(object? v) => v is string { Length: > 0 } s && ThoiGianHoSo.Loi(s) is { } loi ? throw new LoiO(loi) : v;
}

/// <summary>Thông tin một hồ sơ: thêm vào đợt nộp lưu, hoặc sửa.</summary>
public sealed class BieuHoSo : BieuMoHinh<HoSo>
{
    private readonly bool _duLieuCu;

    public BieuHoSo(KhoDb db, DuLieuGui? d, HoSo h, bool suaLoai = true, bool duLieuCu = false, bool dangLap = false)
        : base(db, d, h, ["loai_ho_so", "ma", "tieu_de", "ngay_mo", "thoi_gian_bat_dau", "thoi_gian_ket_thuc", "hinh_thuc", "so_to_trang", "tap_so", "tong_so_tap", "ghi_chu"])
    {
        _duLieuCu = duLieuCu;
        Them("loai_ho_so", OHoSo.Loai(db));
        ThayDoan("tieu_de", 3);
        ThayNgay("ngay_mo");
        foreach (var t in (string[])["thoi_gian_bat_dau", "thoi_gian_ket_thuc"]) this[t].Attrs["placeholder"] = OHoSo.THOI_GIAN;
        if (duLieuCu)
        {
            // Hồ sơ từ sổ cũ: sửa thời hạn theo bìa hồ sơ thực tế và ghi kết quả rà soát.
            Them("thoi_han_cu", OChu.Tao("Thời hạn bảo quản (theo bìa hồ sơ)", 300, false, "Ghi 'Vĩnh viễn' hoặc 'N năm'."));
            Them("can_ra_soat", ODoan.Tao("Điểm cần rà soát", null, false, "Xóa hết khi đã rà soát xong.", 3));
            DatKhoiTao("thoi_han_cu", h.ThoiHanHienThi);
            DatKhoiTao("can_ra_soat", h.CanRaSoat);
        }
        else if (!dangLap) // hồ sơ phòng đang lập (chưa vào đợt): các mục này bắt buộc khi kết thúc hồ sơ
            foreach (var t in (string[])["ma", "thoi_gian_bat_dau", "thoi_gian_ket_thuc", "so_to_trang"]) this[t].Required = true;
        // Quyết định 05/12/2026: ký hiệu thông tin do cán bộ lưu trữ ghi khi tiếp nhận; phòng để trống.
        if (!duLieuCu && h.TrangThai == HoSo.CacTrangThai.NHAP) Bo("ma");
        if (h.LoaiHoSo is { } cu && suaLoai && cu.Bang.TrangThai != BangDanhMuc.CacTrangThai.HIEU_LUC)
            // Danh mục đã có bản sửa đổi: chọn sẵn mục cùng số ký hiệu để người lập không phải tìm lại.
            DatKhoiTao("loai_ho_so", OHoSo.LoaiDangDung(db).FirstOrDefault(l => l.Ma == cu.Ma)?.Id);
        if (!suaLoai) Bo("loai_ho_so");
        GanLop();
    }

    protected override object? SachO(string ten, object? v) => ten is "thoi_gian_bat_dau" or "thoi_gian_ket_thuc" ? OHoSo.ThoiGian(v) : v;

    /// <summary>Đưa thời hạn, điểm rà soát của hồ sơ sổ cũ vào hồ sơ; nơi gọi tự lưu.</summary>
    public HoSo Gan()
    {
        if (_duLieuCu)
        {
            var chu = Chu("thoi_han_cu").Trim();
            if (chu != DoiTuong.ThoiHanHienThi) (DoiTuong.ThoiHanLoai, DoiTuong.ThoiHanSoNam, DoiTuong.ThoiHanHienThi) = SoCu.DocThoiHan(chu);
            DoiTuong.CanRaSoat = Chu("can_ra_soat").Trim();
        }
        return DoiTuong;
    }
}

public sealed class BieuDotNopLuu : BieuMoHinh<DotNopLuu>
{
    public BieuDotNopLuu(KhoDb db, DuLieuGui? d, DotNopLuu dot, IQueryable<DonVi> choPhep) : base(db, d, dot, ["don_vi", "can_cu", "ghi_chu"])
    {
        ThayDoan("ghi_chu", 2);
        O<OChon>("don_vi").Nguon(choPhep.Where(x => x.ConHieuLuc).ThuTuMacDinh());
        GanLop();
    }
}

public sealed class BieuBanQuet : Bieu
{
    public BieuBanQuet(DuLieuGui? d) : base(d)
    {
        Them("ban_quet", OTep.Tao("Bản quét đã ký (PDF)"));
        GanLop();
    }
    protected override object? SachO(string ten, object? v) => KiemTep.Pdf(v);
    public IFormFile Tep => Lay<IFormFile>("ban_quet")!;
}

/// <summary>Ô tải tệp danh sách, kéo thả được; thả tệp là gửi luôn để xem trước (static/js/keo_tha.js).</summary>
public sealed class BieuTepHoSo : Bieu
{
    public BieuTepHoSo(DuLieuGui? d, string nhan = "Tệp danh sách hồ sơ (.xlsx hoặc .csv)", string? kieu = null) : base(d)
    {
        var o = Them("tep", OTep.Tao(nhan));
        o.Attrs["data-keo-tha"] = "";
        o.Attrs["data-tu-gui"] = "";
        if (kieu is not null) o.Attrs["accept"] = kieu;
        GanLop();
    }
    public IFormFile Tep => Lay<IFormFile>("tep")!;
}

public sealed class BieuPhong : BieuMoHinh<Phong>
{
    public BieuPhong(KhoDb db, DuLieuGui? d, Phong p) : base(db, d, p, ["so", "ten", "don_vi", "con_su_dung"])
    {
        O<OChon>("don_vi").Nguon(db.DonVi.Where(x => x.ConHieuLuc).OrderBy(x => x.Ma));
        this["so"].HelpText = "Số phông do lưu trữ quy định, ví dụ 01.";
        GanLop();
    }
}

public sealed class BieuDotNhapKho : BieuMoHinh<DotNhapKho>
{
    public BieuDotNhapKho(KhoDb db, DuLieuGui? d, DotNhapKho dot, IEnumerable<NguoiDung> nguoiNhan) : base(db, d, dot, ["nguoi_nhan", "tinh_trang", "ghi_chu"])
    {
        ThayDoan("ghi_chu", 2);
        var o = O<OChon>("nguoi_nhan");
        o.Required = true;
        o.Nguon(nguoiNhan);
        o.HelpText = "Người có quyền nhập kho. Nếu cán bộ lưu trữ kiêm người quản lý kho thì chọn chính mình; khi đó không cần mẫu M06 (QT 2719).";
        GanLop();
    }
}

/// <summary>Thời hạn mới cho một hoặc nhiều hồ sơ. Không có giá trị mặc định: người sửa tự chọn và ghi căn cứ.</summary>
public sealed class BieuThoiHan : Bieu
{
    private const string DANH_MUC = "DANH_MUC", NHAP_TAY = "NHAP_TAY";
    public bool CoDanhMuc { get; }

    public BieuThoiHan(KhoDb db, DuLieuGui? d) : base(d)
    {
        var (lo, hi) = (CauHinh.Chung.THOI_HAN_NAM_TOI_THIEU, CauHinh.Chung.THOI_HAN_NAM_TOI_DA);
        var loai = OHoSo.LoaiDangDung(db).Include(l => l.Bang);
        CoDanhMuc = loai.Any();
        Them("cach", OChon.TuLuaChon("Cách xác định thời hạn", [(DANH_MUC, "Theo mục danh mục đang hiệu lực"), (NHAP_TAY, "Nhập tay (Vĩnh viễn hoặc số năm)")], kieu: "radio"));
        Them("loai_ho_so", OChon.TuBang("Mục danh mục", loai, OHoSo.NhanLoai, false, "Chọn mục thì hồ sơ được gắn luôn vào loại hồ sơ đó."));
        Them("thoi_han", OChon.TuLuaChon("Thời hạn", [(K.VINH_VIEN, "Vĩnh viễn"), (K.SO_NAM, "Số năm")], false, nhanTrong: "---"));
        Them("so_nam", OSo.Tao("Số năm", false, $"Từ {lo} đến {hi} năm (QĐ 424 Đ9).", lo, hi));
        Them("can_cu", OChu.Tao("Căn cứ", 300, goiY: "Ví dụ: Mục 1203 QĐ 1876/QĐ-NHNo.KH-TH; Theo bìa hồ sơ; Văn bản số ..."));
        Them("xong_ra_soat", OCheck.Tao("Đã rà soát xong (xóa nội dung 'Cần rà soát')"));
        this["cach"].Attrs["class"] = "form-check-input";
        GanLop();
    }

    protected override void SachChung()
    {
        if (Chu("cach") == DANH_MUC)
        {
            if (Loai is null) ThemLoi("loai_ho_so", CoDanhMuc ? "Chọn mục danh mục." : "Chưa có danh mục nào đang hiệu lực; dùng cách nhập tay.");
            DaSach["thoi_han"] = DaSach["so_nam"] = null;
        }
        else if (Chu("cach") == NHAP_TAY)
        {
            DaSach["loai_ho_so"] = null;
            if (Chu("thoi_han") == "") ThemLoi("thoi_han", "Chọn Vĩnh viễn hoặc Số năm.");
            else if (Chu("thoi_han") == K.SO_NAM && So("so_nam") is null or 0 && !CoLoi("so_nam")) ThemLoi("so_nam", "Nhập số năm.");
            else if (Chu("thoi_han") == K.VINH_VIEN) DaSach["so_nam"] = null;
        }
    }

    private LoaiHoSo? Loai => Lay<LoaiHoSo>("loai_ho_so");
    public string HienThiMoi => Loai is { } l ? l.ThoiHanHienThi : Chu("thoi_han") == K.VINH_VIEN ? "Vĩnh viễn" : $"{So("so_nam")} năm";
    public int ApDung(KhoDb db, ICollection<long> ids, NguoiDung nd, string moTaLo = "") =>
        ThoiHan.ApDung(db, ids, nd, Chu("can_cu"), Loai, Chu("thoi_han") is { Length: > 0 } s ? s : null, So("so_nam"), Co("xong_ra_soat"), moTaLo: moTaLo);
}

// ---------------- Phòng lập hồ sơ (QT 2719 Điều 5, mẫu M01–M03) ----------------

/// <summary>Bước 1: mở hồ sơ khi bắt đầu công việc: tên đơn vị, ngày mở, tiêu đề. Ký hiệu thông tin (mã hồ sơ) không có ở đây: cán bộ lưu trữ
/// ghi khi tiếp nhận (quyết định 05/12/2026). congKhai: mở không đăng nhập, thêm danh tính tự khai của người mở.</summary>
public sealed partial class BieuMoHoSo : BieuMoHinh<HoSo>
{
    [GeneratedRegex(@"^[0-9 +.()-]{8,20}$")] private static partial Regex SoDienThoai();

    public BieuMoHoSo(KhoDb db, DuLieuGui? d, HoSo h, IQueryable<DonVi>? choPhep = null, bool congKhai = false)
        : base(db, d, h, ["don_vi", "loai_ho_so", "tieu_de", "ngay_mo", "hinh_thuc", "ghi_chu"])
    {
        Them("loai_ho_so", OHoSo.Loai(db));
        ThayDoan("tieu_de", 3);
        ThayDoan("ghi_chu", 2);
        ThayNgay("ngay_mo");
        this["ngay_mo"].Required = true;
        O<OChon>("don_vi").Nguon((choPhep ?? db.DonVi).Where(x => x.ConHieuLuc).ThuTuMacDinh());
        DatKhoiTao("ngay_mo", Gio.HomNay());
        if (congKhai)
        {
            Them("ho_ten", OChu.Tao("Họ và tên người mở hồ sơ", 150));
            Them("chuc_vu", OChu.Tao("Chức vụ", 150, false));
            Them("so_dien_thoai", OChu.Tao("Số điện thoại", 20, catTrang: false));
        }
        GanLop();
    }

    protected override object? SachO(string ten, object? v) => ten == "so_dien_thoai" && !SoDienThoai().IsMatch((string)v!) ? throw new LoiO("Số điện thoại chưa đúng.") : v;
}

public sealed class BieuVanBan : BieuMoHinh<VanBanHoSo>
{
    private readonly long _hoSoId;
    public BieuVanBan(KhoDb db, DuLieuGui? d, VanBanHoSo v, long hoSoId) : base(db, d, v, ["stt", "so_ky_hieu", "ngay", "trich_yeu", "tac_gia", "to_so", "ghi_chu"])
    {
        _hoSoId = hoSoId;
        ThayNgay("ngay");
        ThayDoan("trich_yeu", 2);
        GanLop();
    }

    protected override object? SachO(string ten, object? v) =>
        ten == "stt" && v is long n && Db.VanBanHoSo.Any(x => x.HoSoId == _hoSoId && x.Stt == n) ? throw new LoiO("Số TT này đã có trong hồ sơ.") : v;
}

/// <summary>Bước 4: kết thúc hồ sơ. Các trường của hồ sơ (tiêu đề, thời gian, số tờ) cùng chứng từ kết thúc.</summary>
public sealed class BieuKetThuc : BieuMoHinh<ChungTuKetThuc>
{
    private static readonly string[] CUA_HO_SO = ["tieu_de", "thoi_gian_bat_dau", "thoi_gian_ket_thuc", "so_to_trang"];
    private readonly HoSo _h;

    public BieuKetThuc(KhoDb db, DuLieuGui? d, ChungTuKetThuc ct, HoSo h)
        : base(db, d, ct, ["ghi_muc_luc", "tu_so", "den_so", "so_trung", "so_khuyet", "dac_diem", "ngay_lap", "phan_bo_sung"])
    {
        _h = h;
        ThayNgay("ngay_lap");
        ThayDoan("dac_diem", 2);
        ThayDoan("phan_bo_sung", 2);
        Them("tieu_de", ODoan.Tao("Tiêu đề hồ sơ", dong: 3));
        Them("thoi_gian_bat_dau", OChu.Tao("Thời gian bắt đầu", 10, goiY: $"Ngày sớm nhất của tài liệu trong hồ sơ: {OHoSo.THOI_GIAN}."));
        Them("thoi_gian_ket_thuc", OChu.Tao("Thời gian kết thúc", 10, goiY: "Ngày muộn nhất của tài liệu trong hồ sơ."));
        Them("so_to_trang", OSo.Tao("Hồ sơ/đơn vị bảo quản này gồm có (số tờ)", nho: 1));
        DatKhoiTao("tieu_de", h.TieuDe);
        DatKhoiTao("thoi_gian_bat_dau", h.ThoiGianBatDau);
        DatKhoiTao("thoi_gian_ket_thuc", h.ThoiGianKetThuc);
        DatKhoiTao("so_to_trang", h.SoToTrang);
        SapXep(CUA_HO_SO);
        GanLop();
    }

    protected override void SachChung()
    {
        if (!CoLoi("tieu_de")) _h.TieuDe = Chu("tieu_de").Trim();
        if (!CoLoi("thoi_gian_bat_dau")) _h.ThoiGianBatDau = Chu("thoi_gian_bat_dau").Trim();
        if (!CoLoi("thoi_gian_ket_thuc")) _h.ThoiGianKetThuc = Chu("thoi_gian_ket_thuc").Trim();
        if (!CoLoi("so_to_trang")) _h.SoToTrang = So("so_to_trang");
        foreach (var (o, l) in _h.KiemTraDayDu(Db)) ThemLoi(o, l);
    }
}
