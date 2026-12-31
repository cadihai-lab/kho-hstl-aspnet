namespace KhoHstl.NghiepVu;

/// <summary>Đọc số nguyên thành chữ tiếng Việt, dùng cho dòng "Viết bằng chữ" trên các mẫu in.</summary>
public static class DocSo
{
    private static readonly string[] CHU = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];
    private static readonly string[] NHOM = ["", "nghìn", "triệu", "tỷ"];

    /// <summary>Đọc 0..999. dayDu: đã có nhóm đứng trước nên phải đọc "không trăm", "lẻ".</summary>
    private static IEnumerable<string> BaSo(int n, bool dayDu)
    {
        var (tram, chuc, dv) = (n / 100, n / 10 % 10, n % 10);
        if (tram > 0 || dayDu) { yield return CHU[tram]; yield return "trăm"; }
        if (chuc == 0) { if (dv > 0 && (tram > 0 || dayDu)) yield return "lẻ"; }
        else if (chuc == 1) yield return "mười";
        else { yield return CHU[chuc]; yield return "mươi"; }
        if (dv > 0) yield return dv == 1 && chuc >= 2 ? "mốt" : dv == 5 && chuc >= 1 ? "lăm" : dv == 4 && chuc >= 2 ? "tư" : CHU[dv];
    }

    public static string Doc(int? so)
    {
        if (so is not { } n) return "";
        if (n == 0) return "Không";
        var nhom = new List<int>();
        for (; n > 0; n /= 1000) nhom.Add(n % 1000);
        var ra = new List<string>();
        for (var i = nhom.Count - 1; i >= 0; i--)
        {
            if (nhom[i] == 0) continue;
            ra.AddRange(BaSo(nhom[i], ra.Count > 0));
            if (i > 0) ra.Add(NHOM[i]);
        }
        var s = string.Join(' ', ra);
        return char.ToUpperInvariant(s[0]) + s[1..];
    }
}
