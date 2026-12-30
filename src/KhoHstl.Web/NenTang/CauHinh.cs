namespace KhoHstl.NenTang;

/// <summary>Các thiết lập của hệ thống, đọc từ mục "KhoHstl" trong appsettings.json và tệp cấu hình của máy chủ. Tên giữ như bản cũ.</summary>
public sealed class CauHinh
{
    /// <summary>Thiết lập đang dùng (gán một lần lúc khởi động).</summary>
    public static CauHinh Chung { get; set; } = new();

    public int PHUT_HET_PHIEN { get; set; } = 30;
    public int SO_LAN_SAI_TOI_DA { get; set; } = 5;
    public int PHUT_KHOA_TAI_KHOAN { get; set; } = 15;
    /// <summary>Mật khẩu tạm mặc định của tài khoản mới, tài khoản đặt lại và tài khoản chuyển từ bản cũ (chi nhánh chọn 30/12/2026).
    /// Lần đăng nhập đầu bắt buộc đổi. Để trống: quản trị phải tự đặt mật khẩu tạm theo quy tắc chung.</summary>
    public string MAT_KHAU_TAM { get; set; } = "1";
    /// <summary>Thời hạn bảo quản có thời hạn: từ 2 đến 70 năm (QĐ 424/QyĐ-HĐTV-VP Điều 9).</summary>
    public int THOI_HAN_NAM_TOI_THIEU { get; set; } = 2;
    public int THOI_HAN_NAM_TOI_DA { get; set; } = 70;
    /// <summary>Hồ sơ kết thúc năm Y, thời hạn N năm hết hạn từ năm Y + N + số này (chi nhánh xác nhận 02/12/2026: 1).</summary>
    public int HO_SO_HET_HAN_CONG_THEM_NAM { get; set; } = 1;
    /// <summary>QĐ 424 Đ18 k4: hủy chậm nhất 15 ngày kể từ ngày có quyết định; k5b: hồ sơ hủy lưu ít nhất 20 năm.</summary>
    public int HUY_HAN_THUC_HIEN_NGAY { get; set; } = 15;
    public int HUY_LUU_HO_SO_NAM { get; set; } = 20;
    public int TEP_TAI_LEN_TOI_DA_MB { get; set; } = 20;
    /// <summary>Các dải địa chỉ được lập phiếu, lập hồ sơ không cần tài khoản.</summary>
    public string MANG_NOI_BO { get; set; } = "10.0.0.0/8,172.16.0.0/12,192.168.0.0/16,127.0.0.0/8,::1/128";
    public int PHIEU_KHONG_DANG_NHAP_MOI_GIO { get; set; } = 3;
    public int LAP_HO_SO_KHONG_DANG_NHAP_MOI_GIO { get; set; } = 20;
    public int TRA_CUU_CONG_KHAI_TOI_DA { get; set; } = 100;
    /// <summary>Thư mục tệp đính kèm (bản quét).</summary>
    public string THU_MUC_TEP { get; set; } = "tep";
    /// <summary>Chuỗi kết nối SQL Server.</summary>
    public string KET_NOI { get; set; } = "";
    /// <summary>Thư mục giữ khóa mã hóa cookie và mã chống giả mạo.</summary>
    public string THU_MUC_KHOA { get; set; } = "khoa";
    public string THU_MUC_GIONG { get; set; } = "giong/vosk-model-vn-0.4";

    /// <summary>Thư mục sao lưu; nơi thứ hai (ổ khác, ổ mạng) để trống nếu chưa có; số ngày giữ bản cũ (0 = không tự xóa).</summary>
    public string SAO_LUU_DIR { get; set; } = "sao_luu";
    public string SAO_LUU_DICH_2 { get; set; } = "";
    public int SAO_LUU_GIU_NGAY { get; set; }

    public long TepToiDaByte => TEP_TAI_LEN_TOI_DA_MB * 1024L * 1024;
}
