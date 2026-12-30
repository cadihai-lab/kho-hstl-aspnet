using KhoHstl.GiaoDien;

namespace KhoHstl.TroLy;

/// <summary>Câu trả lời cho khung chat: các dòng chữ, danh sách bấm được, nút, câu gợi ý.</summary>
public static class KetQua
{
    public static Tui Tao(IEnumerable<string?> dong, string loai = "tra_loi", IEnumerable<Tui>? ds = null, IEnumerable<Tui>? nut = null, IEnumerable<string>? goiY = null) =>
        new() { ["loai"] = loai, ["dong"] = dong.Where(d => !string.IsNullOrEmpty(d)).ToList(), ["ds"] = ds?.ToList() ?? [], ["nut"] = nut?.ToList() ?? [], ["goi_y"] = goiY?.ToList() ?? [] };

    public static Tui Muc(string nhan, string phu, string url) => new() { ["nhan"] = nhan, ["phu"] = phu, ["url"] = url };
    public static Tui Nut(string nhan, string url) => new() { ["nhan"] = nhan, ["url"] = url };
}
