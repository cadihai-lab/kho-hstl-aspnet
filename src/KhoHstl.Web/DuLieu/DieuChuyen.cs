namespace KhoHstl.DuLieu;

/// <summary>Đợt điều chuyển hồ sơ</summary>
public partial class DotDieuChuyen : IThucThe
{
    public static class CacLoai
    {
        public const string DON_VI = "DON_VI";
        public const string HOP = "HOP";
        public const string NGOAI = "NGOAI";
        public static readonly LuaChon TatCa = new(("DON_VI", "Sang đơn vị khác (sáp nhập, chia tách)"), ("HOP", "Sang hộp ở kho khác (trong chi nhánh)"), ("NGOAI", "Ra kho, chi nhánh khác (giao nơi khác quản lý)"));
    }

    public static class CacTruongHop
    {
        public const string KET_THUC = "KET_THUC";
        public const string CHIA = "CHIA";
        public const string TACH = "TACH";
        public const string SAP_NHAP = "SAP_NHAP";
        public const string KHAC = "KHAC";
        public static readonly LuaChon TatCa = new(("KET_THUC", "Đơn vị kết thúc hoạt động (Đ36)"), ("CHIA", "Chia đơn vị, chấm dứt đơn vị cũ (Đ37 k1)"), ("TACH", "Tách đơn vị (Đ37 k2)"), ("SAP_NHAP", "Sáp nhập, hợp nhất, chuyển đổi, điều chỉnh chức năng (Đ37 k3)"), ("KHAC", "Khác (sắp xếp kho, giao nơi khác quản lý…)"));
    }

    public static class CacTrangThai
    {
        public const string NHAP = "NHAP";
        public const string CHO_XAC_NHAN = "CHO_XAC_NHAN";
        public const string DA_DIEU_CHUYEN = "DA_DIEU_CHUYEN";
        public const string HUY = "HUY";
        public static readonly LuaChon TatCa = new(("NHAP", "Đang lập"), ("CHO_XAC_NHAN", "Chờ Lãnh đạo lưu trữ xác nhận"), ("DA_DIEU_CHUYEN", "Đã điều chuyển"), ("HUY", "Đã hủy đợt"));
    }

    public long Id { get; set; }
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = CacLoai.DON_VI;
    public string TruongHopHienThi => CacTruongHop.TatCa.Nhan(TruongHop);
    public string TruongHop { get; set; } = "";
    public string CanCu { get; set; } = "";
    public long? TuDonViId { get; set; }
    public virtual DonVi? TuDonVi { get; set; }
    public long? DenDonViId { get; set; }
    public virtual DonVi? DenDonVi { get; set; }
    public long? TuHopId { get; set; }
    public virtual Hop? TuHop { get; set; }
    public long? DenHopId { get; set; }
    public virtual Hop? DenHop { get; set; }
    public string NoiNhan { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.NHAP;
    public long NguoiLapId { get; set; }
    public virtual NguoiDung NguoiLap { get; set; } = null!;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public long? NguoiXacNhanId { get; set; }
    public virtual NguoiDung? NguoiXacNhan { get; set; }
    public DateTime? ThoiDiemXacNhan { get; set; }
    public string LyDo { get; set; } = "";
    public string BanQuet { get; set; } = "";
    public virtual ICollection<DongDieuChuyen> DsDong { get; set; } = [];
}

/// <summary>Hồ sơ điều chuyển</summary>
public partial class DongDieuChuyen : IThucThe
{
    public long Id { get; set; }
    public long DotId { get; set; }
    public virtual DotDieuChuyen Dot { get; set; } = null!;
    public long HoSoId { get; set; }
    public virtual HoSo HoSo { get; set; } = null!;
    public long DonViCuId { get; set; }
    public virtual DonVi DonViCu { get; set; } = null!;
    public long? HopCuId { get; set; }
    public virtual Hop? HopCu { get; set; }
    public string TrangThaiCu { get; set; } = "";
    public bool ConTrongDot { get; set; } = true;
}
