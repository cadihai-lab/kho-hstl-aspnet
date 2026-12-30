using System.Globalization;
using KhoHstl.GiaoDien;

namespace KhoHstl.Web;

/// <summary>Đọc và ghi lại tham số trên đường dẫn.</summary>
public static class ThamSo
{
    /// <summary>Ngày dạng 2026-12-30; không đọc được thì null.</summary>
    public static DateOnly? Ngay(string? s) => DateOnly.TryParseExact(s, "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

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
