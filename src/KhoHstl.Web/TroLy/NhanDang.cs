using System.Text.RegularExpressions;
using KhoHstl.DuLieu;

namespace KhoHstl.TroLy;

/// <summary>Câu hỏi đã tách: câu chuẩn hóa và các thành phần (mã hồ sơ, vị trí kho, năm, tháng, thời hạn, trạng thái).</summary>
public sealed class CauHoi
{
    public required string Goc { get; init; }
    /// <summary>Đã chuẩn hóa, có khoảng trắng hai đầu.</summary>
    public required string T { get; init; }
    public List<string> Ma { get; set; } = [];
    public List<int> Nam { get; set; } = [];
    public (int Tu, int Den)? KhoangNam { get; set; }
    public (int Thang, int Nam)? Thang { get; set; }
    public string ThoiHan { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DonVi? DonVi { get; set; }
    public ViTri? Kho { get; set; }
}

/// <summary>
/// Nhận dạng câu hỏi tiếng Việt (có dấu hoặc không dấu) bằng quy tắc và từ khóa. Không truy vấn cơ sở dữ liệu: danh sách đơn vị, kho trong phạm vi
/// người hỏi được xem do nơi gọi truyền vào.
/// </summary>
public static partial class NhanDang
{
    /// <summary>Viết tắt thường gặp, áp cho cả câu hỏi và tên đơn vị để so khớp được với nhau.</summary>
    private static readonly Dictionary<string, string> VIET_TAT = new()
    {
        ["hs"] = "ho so", ["hstl"] = "ho so tai lieu", ["pgd"] = "phong giao dich", ["ct"] = "chung tu", ["ctkt"] = "chung tu ke toan", ["tk"] = "tiet kiem", ["vv"] = "vinh vien",
        ["sl"] = "so luong", ["bn"] = "bao nhieu", ["ko"] = "khong", ["k"] = "khong", ["dc"] = "duoc", ["j"] = "gi", ["nk"] = "nha khach", ["tg"] = "thoi gian", ["th"] = "thoi han",
    };

    [GeneratedRegex("[a-z0-9]+(?:[-./][a-z0-9]+)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] public static partial Regex MA();
    [GeneratedRegex(@"(?<!\d)(19[5-9]\d|20[0-9]\d)(?!\d)")] private static partial Regex NAM();
    [GeneratedRegex(@"thang\s*(\d{1,2})\s*(?:/|-|nam\s*)\s*(19\d\d|20\d\d)|(?<![\d/])(\d{1,2})\s*/\s*(19\d\d|20\d\d)(?!\d)")] private static partial Regex THANG();
    [GeneratedRegex(@"tu\s*(?:nam\s*)?(19\d\d|20\d\d)\s*(?:den|toi|-)\s*(?:nam\s*)?(19\d\d|20\d\d)")] private static partial Regex KHOANG_NAM();
    [GeneratedRegex("[?!,;:()\"'“”]+")] private static partial Regex DauCau();
    [GeneratedRegex(@"\s[-–—]+\s")] private static partial Regex Gach();
    [GeneratedRegex(@"\s*[-–—(]\s*")] private static partial Regex TachTen();

    // Số đọc thành chữ (câu hỏi nói bằng giọng): "hai nghìn không trăm mười ba" -> 2013. Sau khi bỏ dấu, "mười" và "mươi" đều thành "muoi"; "năm" vừa
    // là số 5 vừa là "năm" (year), "tư/từ", "sáu/sau", "lăm/làm" cũng trùng nhau, nên các từ đó chỉ là số khi đứng đúng chỗ trong một cụm số.
    private static readonly Dictionary<string, int> CHU_SO = new() { ["khong"] = 0, ["linh"] = 0, ["le"] = 0, ["mot"] = 1, ["hai"] = 2, ["ba"] = 3, ["bon"] = 4, ["sau"] = 6, ["bay"] = 7, ["tam"] = 8, ["chin"] = 9 };
    private static readonly HashSet<string> BOI = ["muoi", "tram", "nghin", "ngan", "trieu"];
    private static bool Linh(string w) => w is "linh" or "le";

    private static bool LaSo(string[] ds, int i, bool trongCum, bool sauThang)
    {
        var w = ds[i];
        var sau = i + 1 < ds.Length ? ds[i + 1] : "";
        var truoc = i > 0 ? ds[i - 1] : "";
        if (BOI.Contains(w) || Linh(w)) return !Linh(w) || trongCum;
        if (w == "nam") return BOI.Contains(sau) || Linh(truoc); // 5 chỉ khi "năm trăm/nghìn/mươi" hoặc "linh năm"
        if (w is "lam" or "tu") return truoc == "muoi"; // mười lăm, hai mươi tư
        if (w == "mot") return truoc == "muoi" || Linh(truoc) || BOI.Contains(sau); // hai mươi mốt, một trăm, linh một
        if (sauThang && !trongCum && CHU_SO.ContainsKey(w)) return true; // tháng ba, tháng bảy
        if (w is "sau" or "bay" or "tam") return trongCum || BOI.Contains(sau); // dễ trùng từ thường: chỉ trong cụm số
        return CHU_SO.ContainsKey(w) && (trongCum || BOI.Contains(sau) || CHU_SO.ContainsKey(sau));
    }

    private static long GiaTriSo(List<string> cum)
    {
        long tong = 0, hien = 0;
        var coSo = false;
        foreach (var w in cum)
        {
            switch (w)
            {
                case "nghin" or "ngan": tong += (hien == 0 ? 1 : hien) * 1000; (hien, coSo) = (0, false); break;
                case "trieu": tong += (hien == 0 ? 1 : hien) * 1000000; (hien, coSo) = (0, false); break;
                case "tram": hien = (coSo ? hien : 1) * 100; coSo = false; break;
                case "muoi":
                    if (coSo && hien % 100 is > 0 and < 10) hien = hien - hien % 10 + hien % 10 * 10;
                    else hien += 10;
                    coSo = false;
                    break;
                default: hien += w switch { "nam" or "lam" => 5, "tu" => 4, _ => CHU_SO.GetValueOrDefault(w) }; coSo = true; break;
            }
        }
        return tong + hien;
    }

    /// <summary>Đổi các cụm số viết bằng chữ (đã bỏ dấu) thành chữ số. Cụm chỉ một chữ số đứng riêng thì giữ nguyên, trừ khi đứng sau "thang" (tháng ba -> tháng 3).</summary>
    public static string SoTuChu(string t)
    {
        var ds = CatTu(t);
        var ra = new List<string>();
        for (var i = 0; i < ds.Length;)
        {
            var (j, cum) = (i, new List<string>());
            var sauThang = ra.Count > 0 && ra[^1] == "thang";
            while (j < ds.Length && LaSo(ds, j, cum.Count > 0, sauThang)) cum.Add(ds[j++]);
            if (cum.Count > 0 && (cum.Count > 1 || sauThang || cum.Exists(w => BOI.Contains(w) || Linh(w))))
            {
                ra.Add(GiaTriSo(cum).ToString());
                i = j;
            }
            else ra.Add(ds[i++]);
        }
        return string.Join(' ', ra);
    }

    public static string[] CatTu(string t) => t.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Chữ thường, bỏ dấu, gom khoảng trắng, đổi số đọc thành chữ số, mở rộng viết tắt (từ đứng riêng).</summary>
    public static string ChuanHoa(string? cau)
    {
        var t = SoTuChu(DauCau().Replace(ChuViet.KhongDau(cau), " "));
        t = Gach().Replace($" {t} ", " ");
        return $" {string.Join(' ', CatTu(t).Select(w => VIET_TAT.GetValueOrDefault(w, w)))} ";
    }

    /// <summary>Câu đã chuẩn hóa có chứa một trong các cụm từ nguyên vẹn không.</summary>
    public static bool Co(string t, params IEnumerable<string> cum) => cum.Any(c => t.Contains($" {c} ", StringComparison.Ordinal));

    public static CauHoi Tach(string? cau)
    {
        var goc = (cau ?? "").Trim();
        if (goc.Length > 300) goc = goc[..300];
        var t = ChuanHoa(goc);
        var ch = new CauHoi { Goc = goc, T = t };
        ch.Ma = [.. MA().Matches(ChuViet.KhongDau(goc)).Select(m => m.Value).Where(m => m.Any(char.IsAsciiLetter) && m.Any(char.IsDigit)).Select(m => m.ToUpperInvariant().Trim('.', '-', '/'))];
        if (KHOANG_NAM().Match(t) is { Success: true } k)
        {
            var (a, b) = (int.Parse(k.Groups[1].Value), int.Parse(k.Groups[2].Value));
            ch.KhoangNam = (Math.Min(a, b), Math.Max(a, b));
        }
        if (THANG().Match(t) is { Success: true } m1)
        {
            var g = m1.Groups[1].Success ? 1 : 3;
            if (int.Parse(m1.Groups[g].Value) is >= 1 and <= 12 and var th) ch.Thang = (th, int.Parse(m1.Groups[g + 1].Value));
        }
        // Năm: bỏ các năm nằm trong mã (VH-KTNQ-CTKT-2010-0005) để không hiểu nhầm.
        var boMa = MA().Matches(t).Select(m => m.Value).Where(m => m.Any(c => c is >= 'a' and <= 'z')).Aggregate(t, (s, m) => s.Replace(m, " "));
        ch.Nam = [.. NAM().Matches(boMa).Select(m => int.Parse(m.Value))];
        ch.ThoiHan = Co(t, "chua co thoi han", "khong co thoi han", "thoi han khac", "chua xac dinh thoi han") ? "KHAC" : Co(t, "vinh vien") ? "VINH_VIEN"
            : Co(t, "co thoi han", "co ky han", "thoi han so nam") ? "SO_NAM" : "";
        ch.TrangThai = Co(t, "chua vao kho", "chua xep", "chua nhap kho", "chua co vi tri", "chua len ke") ? "DA_NOP_LUU" : Co(t, "cho huy", "cho tieu huy") ? "CHO_HUY"
            : Co(t, "da huy", "da tieu huy", "bi huy") ? "DA_HUY" : Co(t, "can ra soat", "thieu thong tin", "ra soat") ? "RA_SOAT"
            : Co(t, "trong kho", "da vao kho", "tren ke", "da xep") ? "TRONG_KHO" : "";
        return ch;
    }

    private static readonly string[] TIEN_TO = ["phong giao dich ", "phong ", "to ", "ban ", "chi nhanh "];

    /// <summary>Các cách gọi một đơn vị: tên đầy đủ, bỏ chữ "Phòng/Tổ/...", phần trước dấu gạch hoặc ngoặc.</summary>
    private static IEnumerable<string> TenGoi(string ten)
    {
        foreach (var goc in new[] { ten, TachTen().Split(ten)[0] })
        {
            var g = ChuanHoa(goc).Trim();
            yield return g;
            if (TIEN_TO.FirstOrDefault(p => g.StartsWith(p, StringComparison.Ordinal)) is { } tt) yield return g[tt.Length..];
        }
    }

    /// <summary>Đơn vị được nhắc tới (khớp dài nhất).</summary>
    public static DonVi? TimDonVi(CauHoi ch, IEnumerable<DonVi> ds)
    {
        DonVi? tot = null;
        var dai = 0;
        foreach (var dv in ds)
            foreach (var u in TenGoi(dv.Ten).Append(ChuanHoa(dv.Ma).Trim()))
                if (u.Length >= 3 && u.Length > dai && Co(ch.T, u)) (tot, dai) = (dv, u.Length);
        return tot;
    }

    /// <summary>Kho nhắc tới bằng tên hoặc mã đứng riêng, ví dụ "kho Vĩnh Hiệp", "kho VH".</summary>
    public static ViTri? TimKho(CauHoi ch, IEnumerable<ViTri> ds) => ds.FirstOrDefault(k =>
    {
        var ten = ChuanHoa(k.Ten).Trim();
        if (ten.StartsWith("kho ", StringComparison.Ordinal)) ten = ten[4..];
        return ten.Length >= 3 && Co(ch.T, ten) || Co(ch.T, $"kho {k.Ma.ToLowerInvariant()}");
    });
}
