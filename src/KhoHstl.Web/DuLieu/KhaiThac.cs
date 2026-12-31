namespace KhoHstl.DuLieu;

/// <summary>Phiếu yêu cầu sử dụng tài liệu</summary>
public partial class PhieuYeuCau : IThucThe
{
    public static class CacHinhThuc
    {
        public const string TAI_CHO = "TAI_CHO";
        public const string MANG_RA = "MANG_RA";
        public const string BAN_SAO = "BAN_SAO";
        public const string BAN_SAO_XAC_THUC = "BAN_SAO_XAC_THUC";
        public static readonly LuaChon TatCa = new(("TAI_CHO", "Đọc tại chỗ (phòng đọc)"), ("MANG_RA", "Mang ra khỏi phòng, kho lưu trữ"), ("BAN_SAO", "Cấp bản sao"), ("BAN_SAO_XAC_THUC", "Cấp bản sao có xác thực"));
    }

    public static class CacTrangThai
    {
        public const string NHAP = "NHAP";
        public const string CHO_KIEM_TRA = "CHO_KIEM_TRA";
        public const string CHO_DUYET = "CHO_DUYET";
        public const string DA_DUYET = "DA_DUYET";
        public const string DANG_SU_DUNG = "DANG_SU_DUNG";
        public const string HOAN_TAT = "HOAN_TAT";
        public const string TRA_LAI = "TRA_LAI";
        public const string TU_CHOI = "TU_CHOI";
        public const string DA_HUY = "DA_HUY";
        public static readonly LuaChon TatCa = new(("NHAP", "Đang lập"), ("CHO_KIEM_TRA", "Chờ người quản lý kho kiểm tra"), ("CHO_DUYET", "Chờ Lãnh đạo lưu trữ duyệt"), ("DA_DUYET", "Đã duyệt, chờ giao"), ("DANG_SU_DUNG", "Đang sử dụng"), ("HOAN_TAT", "Hoàn tất"), ("TRA_LAI", "Trả lại để bổ sung"), ("TU_CHOI", "Không duyệt"), ("DA_HUY", "Người lập đã hủy"));
    }

    public long Id { get; set; }
    public long? NguoiLapId { get; set; }
    public virtual NguoiDung? NguoiLap { get; set; }
    public bool KhongDangNhap { get; set; }
    public string SoDienThoai { get; set; } = "";
    public string? IpLap { get; set; }
    public long? NguoiSuDungId { get; set; }
    public virtual NguoiDung? NguoiSuDung { get; set; }
    public string HoTen { get; set; } = "";
    public string ChucVu { get; set; } = "";
    public long? DonViId { get; set; }
    public virtual DonVi? DonVi { get; set; }
    public bool BenNgoai { get; set; }
    public string CoQuan { get; set; } = "";
    public string GiayGioiThieu { get; set; } = "";
    public string GiayToTuyThan { get; set; } = "";
    public string HinhThucHienThi => CacHinhThuc.TatCa.Nhan(HinhThuc);
    public string HinhThuc { get; set; } = "";
    public string MucDich { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public int SoLuong { get; set; }
    public DateOnly? HanTra { get; set; }
    public string GhiChu { get; set; } = "";
    public bool DaDuyetVanBan { get; set; }
    public string VanBanDeNghi { get; set; } = "";
    public string SoVanBan { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.NHAP;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public DateTime? ThoiDiemGui { get; set; }
    public long? NguoiKiemTraId { get; set; }
    public virtual NguoiDung? NguoiKiemTra { get; set; }
    public DateTime? ThoiDiemKiemTra { get; set; }
    public long? NguoiDuyetId { get; set; }
    public virtual NguoiDung? NguoiDuyet { get; set; }
    public DateTime? ThoiDiemDuyet { get; set; }
    public string YKien { get; set; } = "";
    public string BanQuet { get; set; } = "";
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
    public virtual GiaoNhan? GiaoNhan { get; set; }
}

/// <summary>Một lần giao tài liệu theo phiếu: dòng của sổ M12 và nội dung biên bản M14 (kể cả phần hoàn trả).</summary>
public partial class GiaoNhan : IThucThe
{
    public long Id { get; set; }
    public long PhieuId { get; set; }
    public virtual PhieuYeuCau Phieu { get; set; } = null!;
    public long NguoiGiaoId { get; set; }
    public virtual NguoiDung NguoiGiao { get; set; } = null!;
    public DateTime ThoiGianGiao { get; set; }
    public int SoLuong { get; set; }
    public string NguoiKyBanSao { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public string NguoiTra { get; set; } = "";
    public string ChucVuTra { get; set; } = "";
    public DateTime? ThoiGianTra { get; set; }
    public string TinhTrangTra { get; set; } = "";
    public long? NguoiNhanLaiId { get; set; }
    public virtual NguoiDung? NguoiNhanLai { get; set; }
    public string BanQuet { get; set; } = "";
    public virtual ICollection<BienBanHuHong> DsBienBan { get; set; } = [];
}

/// <summary>M15: biên bản về việc làm hư hỏng/mất tài liệu lưu trữ.</summary>
public partial class BienBanHuHong : IThucThe
{
    public static class CacLoai
    {
        public const string HU_HONG = "HU_HONG";
        public const string MAT = "MAT";
        public static readonly LuaChon TatCa = new(("HU_HONG", "Hư hỏng"), ("MAT", "Mất"));
    }

    public long Id { get; set; }
    public long GiaoNhanId { get; set; }
    public virtual GiaoNhan GiaoNhan { get; set; } = null!;
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string ChucVu { get; set; } = "";
    public string DiaChi { get; set; } = "";
    public string DonViCongTac { get; set; } = "";
    public DateOnly Ngay { get; set; }
    public long NguoiLapId { get; set; }
    public virtual NguoiDung NguoiLap { get; set; } = null!;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public string BanQuet { get; set; } = "";
    public virtual ICollection<DongBienBan> DsDong { get; set; } = [];
}

/// <summary>dong bien ban</summary>
public partial class DongBienBan : IThucThe
{
    public long Id { get; set; }
    public long BienBanId { get; set; }
    public virtual BienBanHuHong BienBan { get; set; } = null!;
    public string SoKyHieu { get; set; } = "";
    public string TrichYeu { get; set; } = "";
    public int? SoTrang { get; set; }
    public string GhiChu { get; set; } = "";
}
