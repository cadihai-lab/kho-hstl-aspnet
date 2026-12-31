using System.Globalization;
using System.Text;

namespace KhoHstl.NenTang;

public static class ChuViet
{
    /// <summary>Bỏ dấu tiếng Việt, về chữ thường, bỏ khoảng trắng hai đầu: "Báo cáo Đợt 1" → "bao cao dot 1".</summary>
    public static string KhongDau(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var ra = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (c == 'đ') ra.Append('d');
            else if (c == 'Đ') ra.Append('D');
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) ra.Append(c);
        }
        return ra.ToString().Trim().ToLowerInvariant();
    }

    /// <summary>Bỏ dấu từng ký tự, giữ nguyên độ dài, để vị trí khớp dùng được cho chuỗi gốc (đã chuẩn hóa NFC).</summary>
    public static string BoDauTungKyTu(string s)
    {
        var ra = new char[s.Length];
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            var k = char.IsSurrogate(c) ? c.ToString() : KhongDau(c.ToString());
            ra[i] = k.Length == 1 ? k[0] : char.ToLowerInvariant(c);
        }
        return new string(ra);
    }

    /// <summary>Ký tự thuộc một từ (chữ, số, gạch dưới).</summary>
    public static bool LaChu(char c) => char.IsLetterOrDigit(c) || c == '_';
}
