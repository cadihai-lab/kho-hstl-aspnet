namespace KhoHstl.DuLieu;

/// <summary>Một phiên thực hành đang mở. Bảng này nằm ở kho thật (schema public); dữ liệu thử nằm trong schema riêng</summary>
public partial class ThucHanhPhien : IThucThe
{
    public long Id { get; set; }
    public int NguoiDungId { get; set; }
    public string MaKichBan { get; set; } = "";
    public string TenSchema { get; set; } = "";
    [TuDongKhiTao] public DateTime BatDau { get; set; }
    public DateTime CapNhat { get; set; }
}
