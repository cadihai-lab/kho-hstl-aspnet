namespace KhoHstl.DuLieu;

/// <summary>Một bảng dữ liệu. ToString() là câu mô tả ghi trong nhật ký.</summary>
public interface IThucThe;

/// <summary>Tự ghi giờ khi thêm mới.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class TuDongKhiTaoAttribute : Attribute;

/// <summary>Tự ghi giờ mỗi lần lưu.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class TuDongKhiLuuAttribute : Attribute;

/// <summary>Dữ liệu không hợp lệ theo quy tắc nghiệp vụ; thông báo hiện cho người dùng.</summary>
public class LoiNghiepVu(string loi) : Exception(loi)
{
    /// <summary>Nhiều câu lỗi cùng lúc.</summary>
    public LoiNghiepVu(IEnumerable<string> ds) : this(string.Join(" ", ds)) => CacLoi = [.. ds];
    public IReadOnlyList<string> CacLoi { get; } = [loi];
    /// <summary>Mã để nơi gọi phân biệt loại lỗi (thường để trống).</summary>
    public string Ma { get; init; } = "";
    /// <summary>Lỗi theo từng ô nhập; trống khi lỗi chung.</summary>
    public Dictionary<string, string> TheoO { get; init; } = [];
}
