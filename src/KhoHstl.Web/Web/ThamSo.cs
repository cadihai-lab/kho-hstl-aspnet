using System.Globalization;
using KhoHstl.GiaoDien;

namespace KhoHstl.Web;

/// <summary>Đọc và ghi lại tham số trên đường dẫn.</summary>
public static class ThamSo
{
    /// <summary>Ngày dạng 2026-12-30; không đọc được thì null.</summary>
    public static DateOnly? Ngay(string? s) => DateOnly.TryParseExact(s, "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>Cặp ngày hợp lệ và đúng thứ tự; ngược lại null.</summary>
    public static (DateOnly Tu, DateOnly Den)? KhoangNgay(string? tu, string? den) => NgayIso(tu) is { } a && NgayIso(den) is { } b && a <= b ? (a, b) : null;
    public static DateOnly? NgayIso(string? s) => DateOnly.TryParseExact(s, ["yyyy-MM-dd", "yyyyMMdd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    /// <summary>Đầu ngày và cuối ngày (giờ Việt Nam) đổi sang giờ lưu trong CSDL.</summary>
    public static (DateTime Tu, DateTime Truoc) ThoiDiem((DateOnly Tu, DateOnly Den) k) => (Gio.SangUtc(k.Tu.ToDateTime(default)), Gio.SangUtc(k.Den.AddDays(1).ToDateTime(default)));

    /// <summary>Đọc lại một chuỗi tham số (phần sau dấu ?).</summary>
    public static DuLieuGui Doc(string chuoi) => new(Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(chuoi));

    public static bool LaSo(string? s) => !string.IsNullOrEmpty(s) && s.All(char.IsAsciiDigit) && s.Length < 19;
    public static long? So(string? s) => LaSo(s) ? long.Parse(s!) : null;

    /// <summary>Các tham số đang lọc, để mẫu điền lại vào ô.</summary>
    public static Tui Loc(DuLieuGui d) => new(d.CacTen.ToDictionary(t => t, t => (object?)d.Lay(t)));

    /// <summary>Ghi lại chuỗi tham số, bỏ các tên nêu ra.</summary>
    public static string Ghi(DuLieuGui d, params string[] bo) =>
        Noi(d.CacTen.Where(t => !bo.Contains(t)).SelectMany(t => d.LayHet(t).Select(v => (t, (object?)v))));

    public static string Noi(IEnumerable<(string Ten, object? GiaTri)> ds) =>
        string.Join('&', ds.Select(x => MaHoa(x.Ten) + "=" + MaHoa(GiaTri.Chu(x.GiaTri))));

    /// <summary>Mã hóa kiểu biểu mẫu: khoảng trắng thành dấu cộng.</summary>
    public static string MaHoa(string s) => BoLocMau.MaHoa(s, "").Replace("%20", "+").Replace("/", "%2F");
}
