namespace KhoHstl.DuLieu;

/// <summary>Đợt xét hủy tài liệu</summary>
public partial class DotXetHuy : IThucThe
{
    public static class CacTrangThai
    {
        public const string LAP_DANH_MUC = "LAP_DANH_MUC";
        public const string HOI_DONG = "HOI_DONG";
        public const string DA_HOP = "DA_HOP";
        public const string DA_QUYET_DINH = "DA_QUYET_DINH";
        public const string DA_BAN_GIAO = "DA_BAN_GIAO";
        public const string HOAN_TAT = "HOAN_TAT";
        public const string DUNG = "DUNG";
        public static readonly LuaChon TatCa = new(("LAP_DANH_MUC", "Lưu trữ đang lập danh mục (M16, M17)"), ("HOI_DONG", "Đã trình, Hội đồng đang xem xét"), ("DA_HOP", "Hội đồng đã họp, chờ quyết định hủy"), ("DA_QUYET_DINH", "Đã có quyết định hủy, chờ bàn giao"), ("DA_BAN_GIAO", "Đã bàn giao, chờ biên bản hủy"), ("HOAN_TAT", "Đã hủy xong"), ("DUNG", "Dừng, không hủy"));
    }

    public long Id { get; set; }
    public string Ten { get; set; } = "";
    public int NamXet { get; set; }
    public long? ChiNhanhId { get; set; }
    public virtual DonVi? ChiNhanh { get; set; }
    public long? PhongId { get; set; }
    public virtual Phong? Phong { get; set; }
    public string TenPhongKhoi { get; set; } = "";
    public bool ThuocDoiTuongThamDinh { get; set; }
    public string TmHinhThanh { get; set; } = "";
    public string TmTongSoXacDinh { get; set; } = "";
    public string TmTongSoChinhLy { get; set; } = "";
    public string TmThoiGian { get; set; } = "";
    public string TmNhomHetHan { get; set; } = "";
    public string TmNhomTrungLap { get; set; } = "";
    public string TmNhomKhac { get; set; } = "";
    public string QdHoiDongSo { get; set; } = "";
    public DateTime? NgayHop { get; set; }
    public string NoiHop { get; set; } = "";
    public string CanCuHop { get; set; } = "";
    public string YKienHop { get; set; } = "";
    public string BieuQuyet { get; set; } = "";
    public DateTime? TongHopLuc { get; set; }
    public string ThamDinhSo { get; set; } = "";
    public string QdHuySo { get; set; } = "";
    public DateOnly? QdHuyNgay { get; set; }
    public string QdHuyNguoiKy { get; set; } = "";
    public DateOnly? BanGiaoNgay { get; set; }
    public string BanGiaoBenGiao { get; set; } = "";
    public string BanGiaoBenNhan { get; set; } = "";
    public DateOnly? HuyNgay { get; set; }
    public string HuyNoi { get; set; } = "";
    public string HuyPhuongPhap { get; set; } = "";
    public string HuyThanhPhan { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.LAP_DANH_MUC;
    public string LyDoDung { get; set; } = "";
    public long NguoiLapId { get; set; }
    public virtual NguoiDung NguoiLap { get; set; } = null!;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public virtual ICollection<DongDanhMuc> DsDong { get; set; } = [];
    public virtual ICollection<ThanhVienHoiDong> DsThanhVien { get; set; } = [];
    public virtual ICollection<TepDot> DsTep { get; set; } = [];
}

/// <summary>Một dòng của Danh mục tài liệu hết thời hạn lưu trữ, trùng lặp (M16).</summary>
public partial class DongDanhMuc : IThucThe
{
    public static class CacLyDo
    {
        public const string HET_HAN = "HET_HAN";
        public const string TRUNG_LAP = "TRUNG_LAP";
        public static readonly LuaChon TatCa = new(("HET_HAN", "Hết thời hạn lưu trữ"), ("TRUNG_LAP", "Trùng lặp"));
    }

    public long Id { get; set; }
    public long DotId { get; set; }
    public virtual DotXetHuy Dot { get; set; } = null!;
    public long HoSoId { get; set; }
    public virtual HoSo HoSo { get; set; } = null!;
    public string LyDoHienThi => CacLyDo.TatCa.Nhan(LyDo);
    public string LyDo { get; set; } = "";
    public bool TuDong { get; set; }
    public string GiaiTrinh { get; set; } = "";
    public bool GiuLai { get; set; }
    public string YKienHoiDong { get; set; } = "";
    public bool DaHuy { get; set; }
    public long NguoiThemId { get; set; }
    public virtual NguoiDung NguoiThem { get; set; } = null!;
    [TuDongKhiTao] public DateTime NgayThem { get; set; }
    public bool ConTrongDanhMuc { get; set; } = true;
    public virtual ICollection<YKienGiuLai> DsYKien { get; set; } = [];
}

/// <summary>Thành viên Hội đồng xét hủy</summary>
public partial class ThanhVienHoiDong : IThucThe
{
    public static class CacVaiTro
    {
        public const string CHU_TICH = "CHU_TICH";
        public const string UY_VIEN = "UY_VIEN";
        public const string THU_KY = "THU_KY";
        public static readonly LuaChon TatCa = new(("CHU_TICH", "Chủ tịch Hội đồng"), ("UY_VIEN", "Ủy viên"), ("THU_KY", "Thư ký Hội đồng"));
    }

    public long Id { get; set; }
    public long DotId { get; set; }
    public virtual DotXetHuy Dot { get; set; } = null!;
    public string HoTen { get; set; } = "";
    public string ChucVu { get; set; } = "";
    public string VaiTroHienThi => CacVaiTro.TatCa.Nhan(VaiTro);
    public string VaiTro { get; set; } = "";
    public long? NguoiDungId { get; set; }
    public virtual NguoiDung? NguoiDung { get; set; }
    public string YKienChung { get; set; } = "";
    public DateTime? GuiLuc { get; set; }
    public long? NguoiGhiId { get; set; }
    public virtual NguoiDung? NguoiGhi { get; set; }
    public bool ConHieuLuc { get; set; } = true;
    public virtual ICollection<YKienGiuLai> DsYKien { get; set; } = [];
}

/// <summary>Hồ sơ mà một thành viên Hội đồng đề nghị giữ lại. Hồ sơ không có dòng ở đây là thành viên đồng ý hủy.</summary>
public partial class YKienGiuLai : IThucThe
{
    public long Id { get; set; }
    public long ThanhVienId { get; set; }
    public virtual ThanhVienHoiDong ThanhVien { get; set; } = null!;
    public long DongId { get; set; }
    public virtual DongDanhMuc Dong { get; set; } = null!;
    public bool GiuLai { get; set; } = true;
    public string LyDo { get; set; } = "";
}

/// <summary>Bản quét các văn bản trong hồ sơ về việc hủy (QĐ 424 Đ18 k5). Tải lại thì giữ bản cũ.</summary>
public partial class TepDot : IThucThe
{
    public static class CacLoai
    {
        public const string M16 = "M16";
        public const string M17 = "M17";
        public const string QD_HOI_DONG = "QD_HOI_DONG";
        public const string M18 = "M18";
        public const string DE_NGHI_THAM_DINH = "DE_NGHI_THAM_DINH";
        public const string THAM_DINH = "THAM_DINH";
        public const string M19 = "M19";
        public const string M20 = "M20";
        public const string M21 = "M21";
        public const string KHAC = "KHAC";
        public static readonly LuaChon TatCa = new(("M16", "Danh mục tài liệu hết thời hạn, trùng lặp (M16) đã ký"), ("M17", "Bản thuyết minh (M17) đã ký"), ("QD_HOI_DONG", "Quyết định thành lập Hội đồng xét hủy"), ("M18", "Biên bản họp Hội đồng (M18) đã ký"), ("DE_NGHI_THAM_DINH", "Văn bản đề nghị thẩm định"), ("THAM_DINH", "Văn bản thẩm định, cho ý kiến của cấp có thẩm quyền"), ("M19", "Quyết định hủy (M19) đã ký, đóng dấu"), ("M20", "Biên bản bàn giao (M20) đã ký"), ("M21", "Biên bản hủy (M21) đã ký"), ("KHAC", "Tài liệu liên quan khác"));
    }

    public long Id { get; set; }
    public long DotId { get; set; }
    public virtual DotXetHuy Dot { get; set; } = null!;
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = "";
    public string Tep { get; set; } = "";
    public string TenGoc { get; set; } = "";
    public long NguoiTaiId { get; set; }
    public virtual NguoiDung NguoiTai { get; set; } = null!;
    [TuDongKhiTao] public DateTime ThoiDiem { get; set; }
}
