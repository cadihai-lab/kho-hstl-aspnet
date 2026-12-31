namespace KhoHstl.DuLieu;

/// <summary>Danh mục hồ sơ (phiên bản)</summary>
public partial class BangDanhMuc : IThucThe
{
    public static class CacTrangThai
    {
        public const string NHAP = "NHAP";
        public const string HIEU_LUC = "HIEU_LUC";
        public const string HET_HIEU_LUC = "HET_HIEU_LUC";
        public static readonly LuaChon TatCa = new(("NHAP", "Nháp"), ("HIEU_LUC", "Đang hiệu lực"), ("HET_HIEU_LUC", "Hết hiệu lực"));
    }

    public long Id { get; set; }
    public string SoQuyetDinh { get; set; } = "";
    public DateOnly NgayQuyetDinh { get; set; }
    public string NguoiKy { get; set; } = "";
    public DateOnly HieuLucTu { get; set; }
    public string TrichYeu { get; set; } = "";
    public long? ThayTheId { get; set; }
    public virtual BangDanhMuc? ThayThe { get; set; }
    public string TepQuyetDinh { get; set; } = "";
    public long? NguoiNhapCuoiId { get; set; }
    public virtual NguoiDung? NguoiNhapCuoi { get; set; }
    public string NguoiDaSua { get; set; } = "[]";
    public string TrangThaiHienThi => CacTrangThai.TatCa.Nhan(TrangThai);
    public string TrangThai { get; set; } = CacTrangThai.NHAP;
    public long? NguoiTaoId { get; set; }
    public virtual NguoiDung? NguoiTao { get; set; }
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public long? NguoiGhiNhanId { get; set; }
    public virtual NguoiDung? NguoiGhiNhan { get; set; }
    public DateTime? ThoiDiemGhiNhan { get; set; }
    public virtual ICollection<BangDanhMuc> DsBiThayTheBoi { get; set; } = [];
    public virtual ICollection<NhomHoSo> DsNhom { get; set; } = [];
    public virtual ICollection<LoaiHoSo> DsLoaiHoSo { get; set; } = [];
}

/// <summary>Nhóm hồ sơ</summary>
public partial class NhomHoSo : IThucThe
{
    public long Id { get; set; }
    public long BangId { get; set; }
    public virtual BangDanhMuc Bang { get; set; } = null!;
    public string Ten { get; set; } = "";
    public int ThuTu { get; set; }
    public virtual ICollection<LoaiHoSo> DsLoaiHoSo { get; set; } = [];
}

/// <summary>Một dòng của danh mục: số và ký hiệu hồ sơ, tên loại, thời hạn bảo quản.</summary>
public partial class LoaiHoSo : IThucThe
{
    public static class CacLoaiThoiHan
    {
        public const string VINH_VIEN = "VINH_VIEN";
        public const string SO_NAM = "SO_NAM";
        public const string KHAC = "KHAC";
        public static readonly LuaChon TatCa = new(("VINH_VIEN", "Vĩnh viễn"), ("SO_NAM", "Số năm"), ("KHAC", "Khác (ghi theo văn bản)"));
    }

    public long Id { get; set; }
    public long BangId { get; set; }
    public virtual BangDanhMuc Bang { get; set; } = null!;
    public long NhomId { get; set; }
    public virtual NhomHoSo Nhom { get; set; } = null!;
    public int Stt { get; set; }
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string LoaiThoiHanHienThi => CacLoaiThoiHan.TatCa.Nhan(LoaiThoiHan);
    public string LoaiThoiHan { get; set; } = "";
    public int? SoNam { get; set; }
    public string ThoiHanNguyenVan { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
}
