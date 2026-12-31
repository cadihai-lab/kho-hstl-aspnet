using System.Text.Json;
using System.Text.RegularExpressions;
using KhoHstl.GiaoDien;
using static KhoHstl.TroLy.KetQua;
using static KhoHstl.TroLy.NhanDang;

namespace KhoHstl.TroLy;

/// <summary>
/// Tra cứu nội dung văn bản quy định: tìm điều khoản theo từ khóa và trích nguyên văn, không diễn giải hay tự viết thêm quy định. QĐ 424 được đọc tự
/// động từ bản quét chi nhánh gửi ngày 05/12/2026 rồi sửa lỗi chữ, nên câu trả lời luôn kèm lời nhắc đối chiếu bản gốc.
/// </summary>
public static partial class VanBan
{
    public sealed class Dieu
    {
        public int So { get; init; }
        public string Ten { get; init; } = "";
        public string Chuong { get; init; } = "";
        public string[] Doan { get; init; } = [];
        internal HashSet<string> TuTen = [], TuMoi = [];
        internal HashSet<string>[] TuDoan = [];
        internal bool[] CoSo = [];
        internal string TenT = "", T = "";
    }

    private sealed record Bo(string VanBan, string Ten, List<Dieu> CacDieu, Dictionary<string, double> Idf);

    private const string MA_424 = "424";
    private static readonly string[] GOI_424 = ["quy dinh hoat dong luu tru"];
    private static readonly string[] CHUA_CO = ["418", "10989"];
    private const string LOI_NHAC = "Trích nguyên văn từ bản scan QĐ 424 do chi nhánh gửi; chữ được đọc tự động nên có thể còn sai sót nhỏ. Khi trích dẫn chính thức, đối chiếu bản gốc.";

    /// <summary>Câu có những cụm này thường hỏi về quy định (không phải hỏi số liệu).</summary>
    public static readonly string[] HOI_QUY_DINH = ["quy dinh", "bao lau", "may ngay", "may nam", "toi da", "toi thieu", "tham quyen", "ai quyet dinh", "ai ky", "nghiem cam", "bi cam", "co duoc",
        "duoc phep", "gom nhung", "gom nhung ai", "la gi", "nhu the nao", "trach nhiem", "hoi dong", "thanh phan", "yeu cau", "nguyen tac", "khai niem", "dinh nghia", "thoi han nop",
        "nop luu trong", "hieu luc"];
    private static readonly HashSet<string> TU_BO = [.. CatTu("""
        cua va la cac co duoc theo trong cho voi khi thi tai ve de nay do mot nhung nhu da se bi tu den ra vao
        o hay hoac neu tren duoi sau truoc gi nao ai bao lau the sao khong phai can toi minh ban anh chi em hoi xin cho biet
        quy dinh dieu khoan diem 424 qd van ban agribank luu tru tai lieu ho so
        """)];
    private const int DOAN_TOI_DA = 4;
    private const double PHU_TOI_THIEU = 0.6;
    private static readonly string[] HOI_THOI_GIAN = ["bao lau", "may ngay", "may nam", "may thang", "khi nao", "bao nhieu nam", "bao nhieu ngay", "lan"];
    /// <summary>Cụm hai từ đều là từ bỏ qua nhưng ghép lại có nghĩa riêng.</summary>
    private static readonly HashSet<(string, string)> CAP_GIU = [("luu", "tru"), ("ho", "so"), ("tai", "lieu")];
    private static readonly string[] GOI_VAN_BAN = ["qd", "quyet dinh", "van ban", "vb", "cong van", "cv", "quy dinh", "thong tu", "nghi dinh", "theo"];

    [GeneratedRegex(@"\d+\s*(ngày|tháng|năm|quý)|hằng (ngày|tháng|năm)|mỗi (quý|năm)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex SoThoiGian();
    [GeneratedRegex(@"^\d+\.")] private static partial Regex Khoan();
    [GeneratedRegex(@" dieu (\d{1,3}) ")] private static partial Regex HoiDieu();

    private static List<string> Tu(string t) => [.. CatTu(ChuanHoa(t)).Where(w => w.Length > 1 && !TU_BO.Contains(w))];

    private static readonly Lazy<Bo> _qd424 = new(() =>
    {
        using var d = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "NoiDung", "qd_424.json")));
        var ds = new List<Dieu>();
        foreach (var x in d.RootElement.GetProperty("dieu").EnumerateArray())
        {
            var (ten, doan) = (x.GetProperty("ten").GetString()!, x.GetProperty("doan").EnumerateArray().Select(p => p.GetString()!).ToArray());
            var y = new Dieu
            {
                So = x.GetProperty("dieu").GetInt32(), Ten = ten, Chuong = x.GetProperty("chuong").GetString()!, Doan = doan, TuTen = [.. Tu(ten)], TuDoan = [.. doan.Select(p => Tu(p).ToHashSet())],
                CoSo = [.. doan.Select(p => SoThoiGian().IsMatch(p))], TenT = ChuanHoa(ten), T = $" {string.Join(' ', doan.Prepend(ten).Select(p => ChuanHoa(p).Trim()))} ",
            };
            y.TuMoi = [.. y.TuTen, .. y.TuDoan.SelectMany(s => s)];
            ds.Add(y);
        }
        var idf = ds.SelectMany(x => x.TuMoi).GroupBy(w => w).ToDictionary(g => g.Key, g => Math.Log(1 + (double)ds.Count / g.Count()));
        return new(d.RootElement.GetProperty("van_ban").GetString()!, d.RootElement.GetProperty("ten").GetString()!, ds, idf);
    });

    /// <summary>Số hiệu văn bản đứng sau một từ chỉ văn bản ("QĐ 424", "văn bản 424"), để không nhầm với số hồ sơ.</summary>
    private static bool GoiSo(string t, string so) => GOI_VAN_BAN.Any(g => Co(t, $"{g} {so}", $"{g} so {so}"));
    public static bool Nhac424(string t) => GoiSo(t, MA_424) || Co(t, GOI_424);
    public static string? ChuaCoNhacToi(string t) => CHUA_CO.FirstOrDefault(m => GoiSo(t, m));
    public static Dieu? LayDieu(int so) => _qd424.Value.CacDieu.Find(x => x.So == so);

    /// <summary>Các điều khớp nhất với câu hỏi, điểm giảm dần, kèm chỉ số các đoạn khớp.</summary>
    private static List<(double Diem, Dieu Dieu, List<int> Chon)> Tim(string cau, int toiDa = 4)
    {
        var (_, _, ds, idf) = _qd424.Value;
        var tu = Tu(cau).Distinct().ToList();
        if (tu.Count == 0) return [];
        var toan = CatTu(ChuanHoa(cau));
        var idfCap = toan.Zip(toan.Skip(1)).Where(c => !(TU_BO.Contains(c.First) && TU_BO.Contains(c.Second)) || CAP_GIU.Contains(c)).Select(c => $" {c.First} {c.Second} ").Distinct()
            .Select(c => (Cap: c, N: ds.Count(x => x.T.Contains(c, StringComparison.Ordinal)))).Where(c => c.N > 0).Select(c => (c.Cap, Idf: Math.Log(1 + (double)ds.Count / c.N))).ToList();
        var hoiTg = Co(ChuanHoa(cau), HOI_THOI_GIAN);
        var kq = new List<(double Diem, Dieu Dieu, List<int> Chon)>();
        foreach (var x in ds)
        {
            var diem = tu.Where(x.TuTen.Contains).Sum(w => idf.GetValueOrDefault(w) * 3);
            var doan = x.TuDoan.Select((s, i) => (Diem: tu.Where(s.Contains).Sum(w => idf.GetValueOrDefault(w)), I: i)).Where(d => d.Diem > 0).Select(d => (Diem: d.Diem + (hoiTg && x.CoSo[d.I] ? 2 : 0), d.I))
                .OrderByDescending(d => d.Diem).ThenByDescending(d => d.I).ToList();
            diem += doan.Take(3).Sum(d => d.Diem) + idfCap.Where(c => x.T.Contains(c.Cap, StringComparison.Ordinal)).Sum(c => 2 * c.Idf) + idfCap.Where(c => x.TenT.Contains(c.Cap, StringComparison.Ordinal)).Sum(c => 3 * c.Idf);
            if (diem > 0) kq.Add((diem, x, [.. doan.Take(DOAN_TOI_DA).Select(d => d.I).Order()]));
        }
        return [.. kq.OrderByDescending(k => k.Diem).Take(toiDa)];
    }

    private static string TieuDe(Dieu x) => $"**QĐ {MA_424}, Điều {x.So}. {x.Ten}**";
    private static string Hoi(int so) => $"#hoi:QĐ {MA_424} điều {so}";

    /// <summary>Toàn văn một điều; null nếu không có điều đó.</summary>
    private static Tui? TraDieu(int so) => LayDieu(so) is not { } x ? null
        : Tao([$"{TieuDe(x)} ({x.Chuong})", .. x.Doan, LOI_NHAC], "van_ban", nut: new[] { so - 1, so + 1 }.Where(k => LayDieu(k) is not null).Select(k => Nut($"Điều {k}", Hoi(k))));

    /// <summary>Trích điều khớp nhất với câu hỏi; null nếu không điều nào đạt ngưỡng.</summary>
    private static Tui? TraLoiCau(string cau, double nguong = 0)
    {
        var kq = Tim(cau);
        if (kq.Count == 0 || kq[0].Diem < nguong) return null;
        var (diem, x, chon) = kq[0];
        if (nguong > 0) // câu không nhắc tên văn bản: đa số từ trong câu phải có trong điều đó, tránh trả lời lạc đề
        {
            var tu = Tu(cau).ToHashSet();
            if (tu.Count == 0 || tu.Count(x.TuMoi.Contains) < PHU_TOI_THIEU * tu.Count) return null;
        }
        // Kèm dòng khoản ("5. ...") đứng trên mỗi đoạn được chọn, để điểm, gạch đầu dòng không bị mất ngữ cảnh.
        var them = new SortedSet<int>(chon);
        foreach (var i in chon.Where(i => !Khoan().IsMatch(x.Doan[i])))
            if (Array.FindLastIndex(x.Doan, i, i + 1, Khoan().IsMatch) is >= 0 and var j) them.Add(j);
        List<string> doan = chon.Count > 0 ? [.. them.Select(i => x.Doan[i])] : [.. x.Doan.Take(DOAN_TOI_DA)];
        return Tao([$"Theo {TieuDe(x)}:", .. doan, doan.Count < x.Doan.Length ? "(Trích các khoản liên quan; bấm \"Xem toàn văn\" để đọc đủ điều này.)" : null, LOI_NHAC], "van_ban",
            kq.Skip(1).Where(k => k.Diem >= diem * 0.5).Select(k => Muc($"Điều {k.Dieu.So}. {k.Dieu.Ten}", $"QĐ {MA_424}", Hoi(k.Dieu.So))), [Nut($"Xem toàn văn Điều {x.So}", Hoi(x.So))]);
    }

    private static Tui MucLuc()
    {
        var d = _qd424.Value;
        return Tao([$"**{d.VanBan}**: {d.Ten}. Có {d.CacDieu.Count} điều. Bấm một điều để đọc, hoặc hỏi thẳng, ví dụ \"theo QĐ 424 thời hạn nộp lưu là bao lâu\"."], "van_ban",
            d.CacDieu.Select(x => Muc($"Điều {x.So}. {x.Ten}", x.Chuong, Hoi(x.So))));
    }

    /// <summary>t: câu đã chuẩn hóa. batBuoc: câu có nhắc tên văn bản nên luôn trả lời.</summary>
    public static Tui? TraLoi(string t, string cau, bool batBuoc = false)
    {
        if (ChuaCoNhacToi(t) is { } chua && !Nhac424(t))
            return Tao([$"Trợ lý chưa có nội dung văn bản số {chua}. Khi chi nhánh gửi bản gốc (Word hoặc PDF), văn bản sẽ được nạp vào để tra cứu. Trợ lý không trả lời theo trí nhớ để tránh trích sai quy định."], "van_ban");
        if (HoiDieu().Match(t) is { Success: true } m && (batBuoc || Co(t, "qd", "quyet dinh", "quy dinh")) && TraDieu(int.Parse(m.Groups[1].Value)) is { } kq) return kq;
        if (!batBuoc) return TraLoiCau(cau, 6.0);
        var bo = GOI_424.Prepend(MA_424).Aggregate(t, (s, g) => s.Replace($" {g} ", " "));
        return Tu(bo).Count == 0 ? MucLuc() : TraLoiCau(cau) ?? MucLuc();
    }
}
