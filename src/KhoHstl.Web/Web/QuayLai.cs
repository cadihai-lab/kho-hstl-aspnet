using KhoHstl.GiaoDien;

namespace KhoHstl.Web;

/// <summary>Nút mũi tên "Quay lại" ở đầu mọi trang con. Trang "cha" ở đây chỉ dùng khi mở thẳng từ đường dẫn, mã QR, dấu trang;
/// bình thường static/js/quay_lai.js đưa về trang vừa xem.</summary>
public static class QuayLai
{
    /// <summary>Trang gốc (có trong menu, hoặc không cần quay lại): không hiện nút.</summary>
    private static readonly HashSet<string> TrangGoc =
    [
        "trang_chu", "dang_nhap", "ho_so_ds", "ho_so_dang_lap", "dot_nop_luu_ds", "nhap_kho_ds", "danh_muc_ds",
        "kho_ds", "hop_ds", "so_ra_vao", "so_chia_khoa", "phieu_ds", "kiem_ke_ds", "dieu_chuyen_ds",
        "dot_xet_huy_ds", "hoi_dong_xet_huy_ds", "bao_cao_thong_ke", "don_vi_ds", "nguoi_dung_ds", "vai_tro_ds", "nhat_ky_ds",
        "tra_cuu_cong_khai", "mo_cong_khai",
    ];

    /// <summary>Tên trang hoặc tiền tố (kết thúc bằng _), trang cha, tên hiện. Dòng đầu tiên khớp được dùng.</summary>
    private static readonly (string Mau, string Cha, string Nhan)[] TrangCha =
    [
        ("ho_so_lap", "ho_so_dang_lap", "Lập hồ sơ"),
        ("ho_so_mo", "ho_so_dang_lap", "Lập hồ sơ"),
        ("ho_so_ket_thuc", "ho_so_dang_lap", "Lập hồ sơ"),
        ("ho_so_thao_tac_lap", "ho_so_dang_lap", "Lập hồ sơ"),
        ("van_ban_xoa", "ho_so_dang_lap", "Lập hồ sơ"),
        ("dot_ho_so_da_lap", "dot_nop_luu_ds", "Nộp lưu"),
        ("dot_xet_huy_", "dot_xet_huy_ds", "Xét hủy"),
        ("hoi_dong_xet_huy_", "hoi_dong_xet_huy_ds", "Hội đồng xét hủy"),
        ("het_han", "dot_xet_huy_ds", "Xét hủy"),
        ("dot_", "dot_nop_luu_ds", "Nộp lưu"),
        ("nhap_kho_", "nhap_kho_ds", "Nhập kho"),
        ("so_m10", "nhap_kho_ds", "Nhập kho"),
        ("du_lieu_cu", "nhap_kho_ds", "Nhập kho"),
        ("ho_so_", "ho_so_ds", "Tra cứu hồ sơ"),
        ("de_xuat_xoa", "ho_so_ds", "Tra cứu hồ sơ"),
        ("phong_", "ho_so_ds", "Tra cứu hồ sơ"),
        ("danh_muc_", "danh_muc_ds", "Danh mục hồ sơ"),
        ("vi_tri_", "kho_ds", "Kho và sơ đồ"),
        ("hop_", "hop_ds", "Hộp, cặp, bìa"),
        ("so_ra_vao_", "so_ra_vao", "Sổ ra vào kho"),
        ("so_chia_khoa_", "so_chia_khoa", "Sổ chìa khóa"),
        ("so_kho_xac_minh", "trang_chu", "Tổng quan"),
        ("phieu_", "phieu_ds", "Phiếu yêu cầu"),
        ("bien_ban_", "phieu_ds", "Phiếu yêu cầu"),
        ("so_m12", "phieu_ds", "Phiếu yêu cầu"),
        ("tep_", "phieu_ds", "Phiếu yêu cầu"),
        ("kiem_ke_", "kiem_ke_ds", "Kiểm kê"),
        ("dieu_chuyen_", "dieu_chuyen_ds", "Điều chuyển"),
        ("don_vi_", "don_vi_ds", "Đơn vị"),
        ("nguoi_dung_", "nguoi_dung_ds", "Người dùng"),
        ("phan_cong_", "nguoi_dung_ds", "Người dùng"),
        ("vai_tro_", "vai_tro_ds", "Vai trò"),
        ("nhat_ky_", "nhat_ky_ds", "Nhật ký"),
        ("lap_phieu_cong_khai", "tra_cuu_cong_khai", "Tra cứu hồ sơ"),
        ("mau_ho_so_cong_khai", "mo_cong_khai", "Lập hồ sơ"),
        ("lap_cong_khai", "mo_cong_khai", "Lập hồ sơ"),
        ("ket_thuc_cong_khai", "mo_cong_khai", "Lập hồ sơ"),
        ("thao_tac_cong_khai", "mo_cong_khai", "Lập hồ sơ"),
        ("bo_van_ban_cong_khai", "mo_cong_khai", "Lập hồ sơ"),
    ];

    public static Tui? Tinh(string ten, bool daDangNhap)
    {
        if (TrangGoc.Contains(ten)) return null;
        var kq = TrangCha.FirstOrDefault(x => ten == x.Mau || x.Mau.EndsWith('_') && ten.StartsWith(x.Mau, StringComparison.Ordinal));
        var (cha, nhan) = kq.Mau is null ? ("trang_chu", "Tổng quan") : (kq.Cha, kq.Nhan);
        if (cha is "trang_chu" or "tra_cuu_cong_khai" && !daDangNhap) return null;
        return new() { ["url"] = DuongDan.Tao(cha), ["nhan"] = nhan };
    }
}
