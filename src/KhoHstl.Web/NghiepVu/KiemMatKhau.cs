using System.IO.Compression;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;

namespace KhoHstl.NghiepVu;

/// <summary>Quy tắc đặt mật khẩu: ít nhất 10 ký tự, không giống tên đăng nhập, không thuộc danh sách phổ biến, không toàn số.</summary>
public static class KiemMatKhau
{
    public const int DO_DAI_TOI_THIEU = 10;
    private const double GIONG_TOI_DA = 0.7;

    private static readonly Lazy<HashSet<string>> PhoBien = new(() =>
    {
        using var s = typeof(KiemMatKhau).Assembly.GetManifestResourceStream("KhoHstl.mat_khau_pho_bien.txt.gz")!;
        using var d = new StreamReader(new GZipStream(s, CompressionMode.Decompress));
        var ra = new HashSet<string>();
        while (d.ReadLine() is { } l) ra.Add(l.Trim());
        return ra;
    });

    /// <summary>Danh sách lỗi; trống là dùng được.</summary>
    /// <summary>Mật khẩu tạm người quản trị vừa đặt: bỏ trống thì lấy mật khẩu tạm mặc định.</summary>
    public static string Tam(string go) => go == "" ? CauHinh.Chung.MAT_KHAU_TAM : go;

    /// <summary>Lỗi của mật khẩu tạm: mật khẩu tạm mặc định luôn được nhận, cái khác theo quy tắc chung.</summary>
    public static List<string> LoiTam(string go, NguoiDung? nd = null) => CauHinh.Chung.MAT_KHAU_TAM is { Length: > 0 } t && Tam(go) == t ? [] : Loi(go, nd);

    public static List<string> Loi(string matKhau, NguoiDung? nd = null)
    {
        var ra = new List<string>();
        if (nd is not null)
            foreach (var (ten, v) in new[] { ("Tên đăng nhập", nd.Username), ("Tên", nd.FirstName), ("Họ", nd.LastName), ("địa chỉ email", nd.Email) })
                if (Giong(matKhau.ToLowerInvariant(), v.ToLowerInvariant())) { ra.Add($"Mật khẩu quá giống với {ten}."); break; }
        if (matKhau.EnumerateRunes().Count() < DO_DAI_TOI_THIEU) ra.Add($"Mật khẩu phải có ít nhất {DO_DAI_TOI_THIEU} ký tự.");
        if (PhoBien.Value.Contains(matKhau.ToLowerInvariant().Trim())) ra.Add("Mật khẩu này quá phổ biến.");
        if (matKhau.Length > 0 && matKhau.All(char.IsDigit)) ra.Add("Mật khẩu này hoàn toàn là số.");
        return ra;
    }

    private static bool Giong(string mk, string v)
    {
        if (v.Length == 0) return false;
        return Regex.Split(v, @"\W+").Append(v).Any(p => !(mk.Length >= 10 * p.Length && p.Length < GIONG_TOI_DA / 2 * mk.Length) && TyLe(mk, p) >= GIONG_TOI_DA);
    }

    /// <summary>Tỷ lệ ký tự chung: 2 × số ký tự trùng / tổng độ dài.</summary>
    private static double TyLe(string a, string b)
    {
        if (a.Length + b.Length == 0) return 1;
        var dem = b.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
        var trung = 0;
        foreach (var c in a) if (dem.TryGetValue(c, out var n) && n > 0) { dem[c] = n - 1; trung++; }
        return 2.0 * trung / (a.Length + b.Length);
    }
}
