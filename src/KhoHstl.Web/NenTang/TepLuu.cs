using System.Text.RegularExpressions;

namespace KhoHstl.NenTang;

/// <summary>Kho tệp đính kèm trên đĩa. CSDL chỉ giữ đường dẫn tương đối, ví dụ "nop_luu/M04.pdf".</summary>
public static class TepLuu
{
    private static string Goc => Path.GetFullPath(CauHinh.Chung.THU_MUC_TEP, AppContext.BaseDirectory);

    /// <summary>Thư mục chứa tệp của từng bảng; {0:yyyy} là năm hiện tại.</summary>
    private static readonly Dictionary<string, string> ThuMuc = new()
    {
        ["PhieuYeuCau.VanBanDeNghi"] = "khai_thac/de_nghi", ["PhieuYeuCau.BanQuet"] = "khai_thac/m13", ["GiaoNhan.BanQuet"] = "khai_thac/m14",
        ["BienBanHuHong.BanQuet"] = "khai_thac/m15", ["BangDanhMuc.TepQuyetDinh"] = "danh_muc", ["DotNopLuu.BanQuet"] = "nop_luu",
        ["DotNhapKho.BanQuet"] = "nhap_kho", ["TepDot.Tep"] = "xet_huy/{0:yyyy}", ["DotDieuChuyen.BanQuet"] = "dieu_chuyen",
    };

    /// <summary>Đường dẫn thật trên đĩa; ném lỗi nếu trỏ ra ngoài kho tệp.</summary>
    public static string DuongThat(string tuongDoi)
    {
        var p = Path.GetFullPath(tuongDoi, Goc);
        return p.StartsWith(Goc.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? p : throw new InvalidOperationException("Đường dẫn tệp không hợp lệ.");
    }

    public static bool Co(string? tuongDoi) => !string.IsNullOrEmpty(tuongDoi) && File.Exists(DuongThat(tuongDoi));
    public static byte[]? Doc(string? tuongDoi) => Co(tuongDoi) ? File.ReadAllBytes(DuongThat(tuongDoi!)) : null;
    public static void Xoa(string? tuongDoi) { if (Co(tuongDoi)) File.Delete(DuongThat(tuongDoi!)); }

    /// <summary>Lưu tệp gửi lên cho cột `bang.cot` ("DotNopLuu.BanQuet"), không ghi đè tệp có sẵn. Trả về đường dẫn tương đối.</summary>
    public static string Luu(IFormFile tep, string bangCot)
    {
        var tm = string.Format(System.Globalization.CultureInfo.InvariantCulture, ThuMuc[bangCot], Gio.HomNay());
        Directory.CreateDirectory(DuongThat(tm));
        var ten = Regex.Replace(Path.GetFileName(tep.FileName.Replace('\\', '/')).Trim().Replace(' ', '_'), @"[^\w.-]", "");
        if (ten is "" or "." or "..") ten = "tep";
        var (than, duoi) = (Path.GetFileNameWithoutExtension(ten), Path.GetExtension(ten));
        if (than.Length > 60) than = than[..60];
        for (var them = ""; ; them = "_" + Guid.NewGuid().ToString("N")[..7])
        {
            var tuongDoi = $"{tm}/{than}{them}{duoi}";
            try
            {
                using var f = new FileStream(DuongThat(tuongDoi), FileMode.CreateNew);
                using var s = tep.OpenReadStream();
                s.CopyTo(f);
                return tuongDoi;
            }
            catch (IOException) when (File.Exists(DuongThat(tuongDoi))) { }
        }
    }
}
