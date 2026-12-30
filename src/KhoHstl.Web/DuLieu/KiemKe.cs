namespace KhoHstl.DuLieu;

/// <summary>Đợt kiểm kê</summary>
public partial class DotKiemKe : IThucThe
{
    public static class CacLoai
    {
        public const string DINH_KY = "DINH_KY";
        public const string DOT_XUAT = "DOT_XUAT";
        public static readonly LuaChon TatCa = new(("DINH_KY", "Định kỳ"), ("DOT_XUAT", "Đột xuất"));
    }

    public static class CacTrangThai
    {
        public const string DANG_KIEM = "DANG_KIEM";
        public const string HOAN_TAT = "HOAN_TAT";
        public const string DUNG = "DUNG";
        public static readonly LuaChon TatCa = new(("DANG_KIEM", "Đang kiểm kê"), ("HOAN_TAT", "Đã kết thúc"), ("DUNG", "Dừng, không hoàn thành"));
    }

    public long Id { get; set; }
    public string Ten { get; set; } = "";
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = CacLoai.DINH_KY;
    public long PhamViId { get; set; }
    public virtual ViTri PhamVi { get; set; } = null!;
    public string CanCu { get; set; } = "";
    public string ThanhPhan { get; set; } = "";
    public string KetLuan { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.DANG_KIEM;
    public string LyDoDung { get; set; } = "";
    public long NguoiLapId { get; set; }
    public virtual NguoiDung NguoiLap { get; set; } = null!;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public DateTime? NgayKetThuc { get; set; }
    public virtual ICollection<HopKiemKe> DsHop { get; set; } = [];
}

/// <summary>Đơn vị kiểm trong đợt, chụp lại lúc lập đợt: một hộp/cặp/bìa, hoặc nhóm hồ sơ để rời tại một tầng kệ</summary>
public partial class HopKiemKe : IThucThe
{
    public long Id { get; set; }
    public long DotId { get; set; }
    public virtual DotKiemKe Dot { get; set; } = null!;
    public long? HopId { get; set; }
    public virtual Hop? Hop { get; set; }
    public long ViTriId { get; set; }
    public virtual ViTri ViTri { get; set; } = null!;
    public bool DaKiem { get; set; }
    public bool KhongTimThay { get; set; }
    public string SaiViTri { get; set; } = "";
    public string TinhTrang { get; set; } = "";
    public long? NguoiKiemId { get; set; }
    public virtual NguoiDung? NguoiKiem { get; set; }
    public DateTime? ThoiDiem { get; set; }
    public virtual ICollection<DongKiemKe> DsDong { get; set; } = [];
}

/// <summary>Kết quả kiểm kê hồ sơ</summary>
public partial class DongKiemKe : IThucThe
{
    public static class CacKetQua
    {
        public const string CHUA_KIEM = "CHUA_KIEM";
        public const string CO = "CO";
        public const string THIEU = "THIEU";
        public const string HU_HONG = "HU_HONG";
        public const string THUA = "THUA";
        public static readonly LuaChon TatCa = new(("CHUA_KIEM", "Chưa kiểm"), ("CO", "Có, đúng"), ("THIEU", "Thiếu"), ("HU_HONG", "Có, hư hỏng"), ("THUA", "Thừa (hệ thống không ghi ở đây)"));
    }

    public long Id { get; set; }
    public long HopKiemKeId { get; set; }
    public virtual HopKiemKe HopKiemKe { get; set; } = null!;
    public long? HoSoId { get; set; }
    public virtual HoSo? HoSo { get; set; }
    public string MoTa { get; set; } = "";
    public bool TheoHeThong { get; set; } = true;
    public bool DangMuon { get; set; }
    public string KetQuaHienThi => CacKetQua.TatCa.Nhan(KetQua);
    public string KetQua { get; set; } = CacKetQua.CHUA_KIEM;
    public string GhiChu { get; set; } = "";
}
