namespace KhoHstl.DuLieu;

/// <summary>Phông lưu trữ. Hồ sơ số và số quản lý đánh liên tục trong mỗi phông.</summary>
public partial class Phong : IThucThe
{
    public long Id { get; set; }
    public string So { get; set; } = "";
    public string Ten { get; set; } = "";
    public long? DonViId { get; set; }
    public virtual DonVi? DonVi { get; set; }
    public bool ConSuDung { get; set; } = true;
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
}

/// <summary>Đợt nộp lưu</summary>
public partial class DotNopLuu : IThucThe
{
    public static class CacTrangThai
    {
        public const string NHAP = "NHAP";
        public const string CHO_TIEP_NHAN = "CHO_TIEP_NHAN";
        public const string CHO_KIEM_SOAT = "CHO_KIEM_SOAT";
        public const string CHO_PHE_DUYET = "CHO_PHE_DUYET";
        public const string DA_TIEP_NHAN = "DA_TIEP_NHAN";
        public const string DA_XOA = "DA_XOA";
        public static readonly LuaChon TatCa = new(("NHAP", "Đơn vị đang lập"), ("CHO_TIEP_NHAN", "Chờ lưu trữ tiếp nhận"), ("CHO_KIEM_SOAT", "Lưu trữ đã nhập, chờ kiểm soát"), ("CHO_PHE_DUYET", "Đã kiểm soát, chờ lãnh đạo phê duyệt"), ("DA_TIEP_NHAN", "Đã phê duyệt, chờ nhập kho"), ("DA_XOA", "Đã xóa (đợt trống)"));
    }

    public long Id { get; set; }
    public long DonViId { get; set; }
    public virtual DonVi DonVi { get; set; } = null!;
    public string CanCu { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.NHAP;
    public long? NguoiLapId { get; set; }
    public virtual NguoiDung? NguoiLap { get; set; }
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public long? NguoiGuiId { get; set; }
    public virtual NguoiDung? NguoiGui { get; set; }
    public DateTime? ThoiDiemGui { get; set; }
    public string LyDoTraLai { get; set; } = "";
    public long? NguoiTiepNhanId { get; set; }
    public virtual NguoiDung? NguoiTiepNhan { get; set; }
    public DateTime? ThoiDiemTiepNhan { get; set; }
    public long? NguoiKiemSoatId { get; set; }
    public virtual NguoiDung? NguoiKiemSoat { get; set; }
    public DateTime? ThoiDiemKiemSoat { get; set; }
    public long? NguoiDuyetId { get; set; }
    public virtual NguoiDung? NguoiDuyet { get; set; }
    public DateTime? ThoiDiemDuyet { get; set; }
    public string BanQuet { get; set; } = "";
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
}

/// <summary>Đợt nhập kho</summary>
public partial class DotNhapKho : IThucThe
{
    public static class CacTrangThai
    {
        public const string NHAP = "NHAP";
        public const string DA_NHAP_KHO = "DA_NHAP_KHO";
        public static readonly LuaChon TatCa = new(("NHAP", "Đang lập"), ("DA_NHAP_KHO", "Đã nhập kho"));
    }

    public long Id { get; set; }
    public long NguoiBanGiaoId { get; set; }
    public virtual NguoiDung NguoiBanGiao { get; set; } = null!;
    public long? NguoiNhanId { get; set; }
    public virtual NguoiDung? NguoiNhan { get; set; }
    public string TinhTrang { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.NHAP;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public DateTime? ThoiDiemNhapKho { get; set; }
    public string BanQuet { get; set; } = "";
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
}

/// <summary>Hồ sơ</summary>
public partial class HoSo : IThucThe
{
    public static class CacHinhThuc
    {
        public const string GIAY = "GIAY";
        public const string DIEN_TU = "DIEN_TU";
        public static readonly LuaChon TatCa = new(("GIAY", "Giấy"), ("DIEN_TU", "Điện tử"));
    }

    public static class CacTrangThai
    {
        public const string NHAP = "NHAP";
        public const string CHO_TIEP_NHAN = "CHO_TIEP_NHAN";
        public const string DA_NOP_LUU = "DA_NOP_LUU";
        public const string TRONG_KHO = "TRONG_KHO";
        public const string CHO_HUY = "CHO_HUY";
        public const string DA_HUY = "DA_HUY";
        public const string DA_CHUYEN_DI = "DA_CHUYEN_DI";
        public const string HUY_NHAP = "HUY_NHAP";
        public static readonly LuaChon TatCa = new(("NHAP", "Đơn vị đang lập"), ("CHO_TIEP_NHAN", "Đã gửi lưu trữ, chờ nhập, kiểm soát, phê duyệt"), ("DA_NOP_LUU", "Đã phê duyệt nộp lưu, chưa vào kho"), ("TRONG_KHO", "Trong kho"), ("CHO_HUY", "Đã có quyết định hủy, chờ tiêu hủy"), ("DA_HUY", "Đã tiêu hủy"), ("DA_CHUYEN_DI", "Đã chuyển ra kho, chi nhánh khác"), ("HUY_NHAP", "Đã hủy nháp, đã xóa"));
    }

    public static class CacNguon
    {
        public const string NOP_LUU = "NOP_LUU";
        public const string DU_LIEU_CU = "DU_LIEU_CU";
        public static readonly LuaChon TatCa = new(("NOP_LUU", "Nộp lưu trên hệ thống"), ("DU_LIEU_CU", "Nhập dữ liệu cũ"));
    }

    public long Id { get; set; }
    public long DonViId { get; set; }
    public virtual DonVi DonVi { get; set; } = null!;
    public string Ma { get; set; } = "";
    public long? LoaiHoSoId { get; set; }
    public virtual LoaiHoSo? LoaiHoSo { get; set; }
    public string TieuDe { get; set; } = "";
    public DateOnly? NgayMo { get; set; }
    public string ThoiGianBatDau { get; set; } = "";
    public string ThoiGianKetThuc { get; set; } = "";
    public int? NamKetThuc { get; set; }
    public string HinhThucHienThi => CacHinhThuc.TatCa.Nhan(HinhThuc);
    public string HinhThuc { get; set; } = CacHinhThuc.GIAY;
    public int? SoToTrang { get; set; }
    public int? TapSo { get; set; }
    public int? TongSoTap { get; set; }
    public string GhiChu { get; set; } = "";
    public string ThoiHanLoai { get; set; } = "";
    public int? ThoiHanSoNam { get; set; }
    public string ThoiHanHienThi { get; set; } = "";
    public string ThoiHanCanCu { get; set; } = "";
    public long? PhongId { get; set; }
    public virtual Phong? Phong { get; set; }
    public int? SoQuanLy { get; set; }
    public int? HoSoSo { get; set; }
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.NHAP;
    public string NguonHienThi => CacNguon.TatCa.Nhan(Nguon);
    public string Nguon { get; set; } = CacNguon.NOP_LUU;
    public long? DotNopLuuId { get; set; }
    public virtual DotNopLuu? DotNopLuu { get; set; }
    public long? DotNhapKhoId { get; set; }
    public virtual DotNhapKho? DotNhapKho { get; set; }
    public long? HopId { get; set; }
    public virtual Hop? Hop { get; set; }
    public long? ViTriId { get; set; }
    public virtual ViTri? ViTri { get; set; }
    public string SoCuThoiGian { get; set; } = "";
    public string SoCuNgayKetThuc { get; set; } = "";
    public string SoCuViTri { get; set; } = "";
    public DateOnly? SoCuNgayNhap { get; set; }
    public string SoCuNguon { get; set; } = "";
    public string TimKiem { get; set; } = "";
    public string TimKiemCongKhai { get; set; } = "";
    public DateOnly? NgayBatDauTim { get; set; }
    public DateOnly? NgayKetThucTim { get; set; }
    public string CanRaSoat { get; set; } = "";
    public long? NguoiTaoId { get; set; }
    public virtual NguoiDung? NguoiTao { get; set; }
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    [TuDongKhiLuu] public DateTime NgayCapNhat { get; set; }
    public virtual ICollection<VanBanHoSo> DsVanBan { get; set; } = [];
    public virtual ChungTuKetThuc? ChungTuKetThuc { get; set; }
    public virtual LapKhongDangNhap? LapKhongDangNhap { get; set; }
    public virtual ICollection<DeXuatXoa> DsDeXuatXoa { get; set; } = [];
    public virtual ICollection<PhieuYeuCau> DsPhieuKhaiThac { get; set; } = [];
    public virtual ICollection<DongDanhMuc> DsDongXetHuy { get; set; } = [];
    public virtual ICollection<DongDieuChuyen> DsDieuChuyen { get; set; } = [];
}

/// <summary>Một dòng mục lục văn bản (QT 2719 mẫu M02), phòng nhập dần trong khi lập hồ sơ (Điều 5).</summary>
public partial class VanBanHoSo : IThucThe
{
    public long Id { get; set; }
    public long HoSoId { get; set; }
    public virtual HoSo HoSo { get; set; } = null!;
    public int Stt { get; set; }
    public string SoKyHieu { get; set; } = "";
    public DateOnly? Ngay { get; set; }
    public string TrichYeu { get; set; } = "";
    public string TacGia { get; set; } = "";
    public string ToSo { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public long? NguoiGhiId { get; set; }
    public virtual NguoiDung? NguoiGhi { get; set; }
    [TuDongKhiTao] public DateTime ThoiDiemGhi { get; set; }
    public string TimKiem { get; set; } = "";
}

/// <summary>Thông tin mô tả (M02) / chứng từ kết thúc (M03) khi kết thúc hồ sơ (QT 2719 Điều 5 Bước 4).</summary>
public partial class ChungTuKetThuc : IThucThe
{
    public long HoSoId { get; set; }
    public virtual HoSo HoSo { get; set; } = null!;
    public bool GhiMucLuc { get; set; }
    public string TuSo { get; set; } = "";
    public string DenSo { get; set; } = "";
    public string SoTrung { get; set; } = "";
    public string SoKhuyet { get; set; } = "";
    public string DacDiem { get; set; } = "";
    public DateOnly NgayLap { get; set; }
    public string PhanBoSung { get; set; } = "";
    public long? NguoiLapId { get; set; }
    public virtual NguoiDung? NguoiLap { get; set; }
    [TuDongKhiLuu] public DateTime ThoiDiemGhi { get; set; }
}

/// <summary>Hồ sơ phòng mở không cần đăng nhập (người dùng chọn 05/12/2026), chỉ từ máy trong mạng nội bộ.</summary>
public partial class LapKhongDangNhap : IThucThe
{
    public long HoSoId { get; set; }
    public virtual HoSo HoSo { get; set; } = null!;
    public string HoTen { get; set; } = "";
    public string ChucVu { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public string? IpTao { get; set; }
    public string MaSuaBam { get; set; } = "";
    [TuDongKhiTao] public DateTime ThoiDiem { get; set; }
}

/// <summary>Đề xuất xóa hồ sơ đã được phê duyệt nộp lưu hoặc đã vào kho (người dùng 06/12/2026).</summary>
public partial class DeXuatXoa : IThucThe
{
    public static class CacTrangThai
    {
        public const string CHO_DUYET = "CHO_DUYET";
        public const string DA_DUYET = "DA_DUYET";
        public const string TU_CHOI = "TU_CHOI";
        public const string RUT_LAI = "RUT_LAI";
        public static readonly LuaChon TatCa = new(("CHO_DUYET", "Chờ lãnh đạo duyệt"), ("DA_DUYET", "Đã duyệt, hồ sơ đã xóa"), ("TU_CHOI", "Lãnh đạo không duyệt"), ("RUT_LAI", "Người đề xuất rút lại"));
    }

    public long Id { get; set; }
    public long HoSoId { get; set; }
    public virtual HoSo HoSo { get; set; } = null!;
    public string LyDo { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.CHO_DUYET;
    public long NguoiDeXuatId { get; set; }
    public virtual NguoiDung NguoiDeXuat { get; set; } = null!;
    [TuDongKhiTao] public DateTime ThoiDiemDeXuat { get; set; }
    public string TrangThaiHsLucDeXuat { get; set; } = "";
    public long? NguoiDuyetId { get; set; }
    public virtual NguoiDung? NguoiDuyet { get; set; }
    public DateTime? ThoiDiemDuyet { get; set; }
    public string LyDoTuChoi { get; set; } = "";
    public string NoiDatCu { get; set; } = "";
}
