namespace KhoHstl.NenTang;

/// <summary>Giờ của hệ thống. CSDL lưu giờ UTC chính xác tới micro giây (như bản cũ); hiển thị theo giờ Việt Nam.</summary>
public static class Gio
{
    // Tự đặt UTC+7 thay vì tra "Asia/Ho_Chi_Minh": Windows Server 2019 không có bảng tên múi giờ kiểu này.
    public static readonly TimeZoneInfo VietNam = TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "Việt Nam", "Việt Nam");

    /// <summary>Đồng hồ thay thế khi kiểm thử; bình thường để trống.</summary>
    internal static Func<DateTime>? DongHo { get; set; }

    public static DateTime BayGio() => CatMicro(DongHo?.Invoke() ?? DateTime.UtcNow);

    public static DateTime CatMicro(DateTime d) => new(d.Ticks - d.Ticks % 10, DateTimeKind.Utc);

    public static DateTime DiaPhuong(DateTime utc) =>
        utc.Kind == DateTimeKind.Unspecified ? utc
        : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), VietNam);

    /// <summary>Giờ Việt Nam người dùng nhập trên biểu mẫu sang UTC.</summary>
    public static DateTime SangUtc(DateTime diaPhuong) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(diaPhuong, DateTimeKind.Unspecified), VietNam);

    public static DateOnly HomNay() => DateOnly.FromDateTime(DiaPhuong(BayGio()));
}
