namespace KhoHstl.DuLieu;

/// <summary>Phiên làm việc của một trình duyệt. CSDL chỉ giữ mã băm; mã thật nằm trong cookie của trình duyệt.</summary>
public class PhienDangNhap
{
    public string MaBam { get; set; } = "";
    public long? NguoiDungId { get; set; }
    public DateTime HetHan { get; set; }
    public string DuLieu { get; set; } = "{}";
}
