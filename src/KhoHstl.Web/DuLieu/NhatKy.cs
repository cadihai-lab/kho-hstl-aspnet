namespace KhoHstl.DuLieu;

/// <summary>Nhật ký thao tác. Chỉ được thêm mới.</summary>
public partial class NhatKyHeThong : IThucThe
{
    public static class CacHanhDong
    {
        public const string DANG_NHAP = "DANG_NHAP";
        public const string DANG_NHAP_SAI = "DANG_NHAP_SAI";
        public const string TAM_KHOA = "TAM_KHOA";
        public const string DANG_XUAT = "DANG_XUAT";
        public const string DOI_MAT_KHAU = "DOI_MAT_KHAU";
        public const string DAT_LAI_MAT_KHAU = "DAT_LAI_MAT_KHAU";
        public const string TAO = "TAO";
        public const string SUA = "SUA";
        public const string XOA = "XOA";
        public const string XEM = "XEM";
        public const string TU_CHOI = "TU_CHOI";
        public const string KIEM_TRA_NHAT_KY = "KIEM_TRA_NHAT_KY";
        public const string NHAP_DU_LIEU = "NHAP_DU_LIEU";
        public const string GHI_NHAN_BAN_HANH = "GHI_NHAN_BAN_HANH";
        public const string DI_CHUYEN = "DI_CHUYEN";
        public const string IN_NHAN = "IN_NHAN";
        public const string XUAT_DU_LIEU = "XUAT_DU_LIEU";
        public const string THUC_HANH = "THUC_HANH";
        public static readonly LuaChon TatCa = new(("DANG_NHAP", "Đăng nhập"), ("DANG_NHAP_SAI", "Đăng nhập sai"), ("TAM_KHOA", "Tạm khóa do sai mật khẩu"), ("DANG_XUAT", "Đăng xuất"), ("DOI_MAT_KHAU", "Đổi mật khẩu"), ("DAT_LAI_MAT_KHAU", "Đặt lại mật khẩu"), ("TAO", "Tạo mới"), ("SUA", "Sửa"), ("XOA", "Xóa"), ("XEM", "Xem"), ("TU_CHOI", "Bị từ chối truy cập"), ("KIEM_TRA_NHAT_KY", "Kiểm tra toàn vẹn nhật ký"), ("NHAP_DU_LIEU", "Nhập dữ liệu từ tệp"), ("GHI_NHAN_BAN_HANH", "Ghi nhận ban hành"), ("DI_CHUYEN", "Di chuyển"), ("IN_NHAN", "In nhãn"), ("XUAT_DU_LIEU", "Xuất dữ liệu"), ("THUC_HANH", "Thực hành (bắt đầu, kết thúc kho thử)"));
    }

    public long Id { get; set; }
    public DateTime ThoiGian { get; set; }
    public long? NguoiDungId { get; set; }
    public virtual NguoiDung? NguoiDung { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string? DiaChiIp { get; set; }
    public string HanhDongHienThi => CacHanhDong.TatCa.Nhan(HanhDong);
    public string HanhDong { get; set; } = "";
    public string DoiTuong { get; set; } = "";
    public string DoiTuongId { get; set; } = "";
    public string MoTa { get; set; } = "";
    public string? DuLieuTruoc { get; set; }
    public string? DuLieuSau { get; set; }
    public string HashTruoc { get; set; } = "";
    public string Hash { get; set; } = "";
}
