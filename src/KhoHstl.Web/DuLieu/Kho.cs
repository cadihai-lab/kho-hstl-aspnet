namespace KhoHstl.DuLieu;

/// <summary>Vị trí kho</summary>
public partial class ViTri : IThucThe
{
    public static class CacLoai
    {
        public const string KHO = "KHO";
        public const string PHONG = "PHONG";
        public const string GIA = "GIA";
        public const string KE = "KE";
        public const string NGAN = "NGAN";
        public static readonly LuaChon TatCa = new(("KHO", "Kho"), ("PHONG", "Phòng"), ("GIA", "Giá"), ("KE", "Kệ"), ("NGAN", "Ngăn"));
    }

    public long Id { get; set; }
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = "";
    public long? ViTriChaId { get; set; }
    public virtual ViTri? ViTriCha { get; set; }
    public long? KhoId { get; set; }
    public virtual ViTri? Kho { get; set; }
    public long? DonViQuanLyId { get; set; }
    public virtual DonVi? DonViQuanLy { get; set; }
    public string TenPhong { get; set; } = "";
    public int? SucChuaHop { get; set; }
    public bool ConSuDung { get; set; } = true;
    public string GhiChu { get; set; } = "";
    public string? SoDo { get; set; }
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    [TuDongKhiLuu] public DateTime NgayCapNhat { get; set; }
    public virtual ICollection<ViTri> DsViTriCon { get; set; } = [];
    public virtual ICollection<Hop> DsHop { get; set; } = [];
    public virtual ICollection<SoRaVaoKho> DsSoRaVao { get; set; } = [];
    public virtual ICollection<SoBanGiaoChiaKhoa> DsSoChiaKhoa { get; set; } = [];
    public virtual ICollection<HoSo> DsHoSoDeRoi { get; set; } = [];
}

/// <summary>Hộp/cặp/bìa tài liệu</summary>
public partial class Hop : IThucThe
{
    public static class CacLoai
    {
        public const string HOP = "HOP";
        public const string CAP = "CAP";
        public const string BIA = "BIA";
        public static readonly LuaChon TatCa = new(("HOP", "Hộp"), ("CAP", "Cặp"), ("BIA", "Bìa"));
    }

    public long Id { get; set; }
    public string Ma { get; set; } = "";
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = CacLoai.HOP;
    public long ViTriId { get; set; }
    public virtual ViTri ViTri { get; set; } = null!;
    public long DonViId { get; set; }
    public virtual DonVi DonVi { get; set; } = null!;
    public string TuHoSo { get; set; } = "";
    public string DenHoSo { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public bool ConSuDung { get; set; } = true;
    public long? NguoiTaoId { get; set; }
    public virtual NguoiDung? NguoiTao { get; set; }
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    [TuDongKhiLuu] public DateTime NgayCapNhat { get; set; }
    public virtual ICollection<DiChuyenHop> DsLichSu { get; set; } = [];
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
}

/// <summary>Lịch sử đặt và di chuyển hộp. Chỉ ghi thêm.</summary>
public partial class DiChuyenHop : IThucThe
{
    public long Id { get; set; }
    public long HopId { get; set; }
    public virtual Hop Hop { get; set; } = null!;
    public long? TuViTriId { get; set; }
    public virtual ViTri? TuViTri { get; set; }
    public long DenViTriId { get; set; }
    public virtual ViTri DenViTri { get; set; } = null!;
    public string LyDo { get; set; } = "";
    public long NguoiThucHienId { get; set; }
    public virtual NguoiDung NguoiThucHien { get; set; } = null!;
    [TuDongKhiTao] public DateTime ThoiDiem { get; set; }
}

/// <summary>Sổ đăng ký ra vào kho (QT 2719 Điều 10 k2, mẫu M09), nhập trên phần mềm theo ghi chú Phụ lục mẫu biểu.</summary>
public partial class SoRaVaoKho : IThucThe
{
    public static class CacTrangThai
    {
        public const string CHO_DUYET = "CHO_DUYET";
        public const string DA_DUYET = "DA_DUYET";
        public const string TU_CHOI = "TU_CHOI";
        public static readonly LuaChon TatCa = new(("CHO_DUYET", "Chờ duyệt"), ("DA_DUYET", "Đã duyệt"), ("TU_CHOI", "Từ chối"));
    }

    public long Id { get; set; }
    public long KhoId { get; set; }
    public virtual ViTri Kho { get; set; } = null!;
    public DateOnly Ngay { get; set; }
    public TimeOnly GioVao { get; set; }
    public TimeOnly? GioRa { get; set; }
    public string MucDich { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public long NguoiGhiId { get; set; }
    public virtual NguoiDung NguoiGhi { get; set; } = null!;
    [TuDongKhiTao] public DateTime ThoiDiemGhi { get; set; }
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.CHO_DUYET;
    public long? NguoiDuyetId { get; set; }
    public virtual NguoiDung? NguoiDuyet { get; set; }
    public string LanhDaoDuyet { get; set; } = "";
    public DateTime? ThoiDiemDuyet { get; set; }
    public string LyDoTuChoi { get; set; } = "";
    public Guid MaXacMinh { get; set; } = Guid.NewGuid();
}

/// <summary>Sổ bàn giao chìa khóa (QT 2719 Điều 9, mẫu M11), nhập trên phần mềm. Chỉ ghi thêm.</summary>
public partial class SoBanGiaoChiaKhoa : IThucThe
{
    public static class CacLoai
    {
        public const string HANG_NGAY = "HANG_NGAY";
        public const string DU_PHONG = "DU_PHONG";
        public static readonly LuaChon TatCa = new(("HANG_NGAY", "Chìa khóa hàng ngày"), ("DU_PHONG", "Chìa khóa dự phòng"));
    }

    public long Id { get; set; }
    public long KhoId { get; set; }
    public virtual ViTri Kho { get; set; } = null!;
    public DateTime ThoiGian { get; set; }
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = "";
    public string LyDo { get; set; } = "";
    public string NguoiQuanLyKho { get; set; } = "";
    public string NguoiGiuDuPhong { get; set; } = "";
    public string DiaChiGui { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public long NguoiGhiId { get; set; }
    public virtual NguoiDung NguoiGhi { get; set; } = null!;
    [TuDongKhiTao] public DateTime ThoiDiemGhi { get; set; }
    public long? NguoiNhanId { get; set; }
    public virtual NguoiDung? NguoiNhan { get; set; }
    public DateTime? ThoiDiemXacNhan { get; set; }
    public Guid MaXacMinh { get; set; } = Guid.NewGuid();
}
