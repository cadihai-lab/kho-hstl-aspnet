using System.Text.Json;

namespace KhoHstl.TroLy;

/// <summary>Hướng dẫn nghiệp vụ của trợ lý (NoiDung/tro_ly_huong_dan.json). Chỉ tóm tắt các bước làm trên hệ thống và dẫn đúng điều khoản mà phần mềm
/// đã áp dụng; sửa nội dung thì phải đối chiếu văn bản gốc, mỗi mục ghi căn cứ để người đọc tự kiểm tra.</summary>
public static class HuongDanTroLy
{
    public sealed record NutTrang(string Nhan, string Trang, string[]? Quyen);
    public sealed record Muc(string Ten, string[] TuKhoa, string CanCu, string[] Buoc, NutTrang[] Nut);
    private sealed record Bo(string ChuY, string[] TuHoiCach, Muc[] ChuDe);

    private static readonly Lazy<Bo> _bo = new(() => JsonSerializer.Deserialize<Bo>(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "NoiDung", "tro_ly_huong_dan.json")),
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!);

    public static string CHU_Y => _bo.Value.ChuY;
    public static string[] TU_HOI_CACH => _bo.Value.TuHoiCach;

    /// <summary>Chủ đề có từ khóa dài nhất khớp với câu đã chuẩn hóa.</summary>
    public static Muc? ChuDe(string t) => _bo.Value.ChuDe.SelectMany(c => c.TuKhoa.Select(k => (c, k))).Where(x => NhanDang.Co(t, x.k)).OrderByDescending(x => x.k.Length).Select(x => x.c).FirstOrDefault();
}
