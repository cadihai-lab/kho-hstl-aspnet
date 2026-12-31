using KhoHstl.DuLieu;

namespace KhoHstl.NghiepVu;

/// <summary>Người dùng và máy khách của yêu cầu web hiện tại.</summary>
public class NguCanh
{
    public NguoiDung? NguoiDung { get; set; }
    public string? Ip { get; set; }
    /// <summary>Tên kho thử khi đang thực hành; null là kho thật (xem ChuyenKho).</summary>
    public string? KhoThu { get; set; }

    /// <summary>Phân công đã đọc trong yêu cầu này (xem PhanQuyen).</summary>
    public Dictionary<(long, DateOnly), List<PhanCong>> BoNhoPhanCong { get; } = [];
    public Dictionary<long, HashSet<long>> BoNhoDonViCon { get; } = [];

    public void XoaBoNhoQuyen()
    {
        BoNhoPhanCong.Clear();
        BoNhoDonViCon.Clear();
    }
}
