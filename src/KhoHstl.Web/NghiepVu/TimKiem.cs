using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.NghiepVu;

/// <summary>Một từ khóa đã hiểu: chữ, ngày, hoặc mã phòng / vị trí / hộp.</summary>
public sealed class TuKhoa
{
    public required string Goc { get; init; }
    public required string Chu { get; set; }
    public (DateOnly Tu, DateOnly Den)? Ngay { get; set; }
    public bool Cum { get; init; }
    public object? DoiTuong { get; set; }

    /// <summary>Nhãn hiện trên trang: cách hệ thống đã hiểu từ khóa này; trống nếu là từ thường.</summary>
    public string Nhan => DoiTuong switch
    {
        DonVi d => $"Đơn vị: {d.Ten}",
        ViTri v => $"Vị trí: {v.Ma}",
        Hop h => $"Hộp/cặp/bìa số {h.Ma}",
        _ when Ngay is var (a, b) => a == b ? $"Ngày {a:dd'/'MM'/'yyyy}"
            : (a.Month, a.Day, b.Month, b.Day) == (1, 1, 12, 31) ? $"Năm {a.Year}" : $"Tháng {a:MM'/'yyyy}",
        _ => Cum ? $"Cụm “{Goc}”" : "",
    };
}

public sealed class PhanTich
{
    public List<TuKhoa> Tu { get; } = [];
    /// <summary>Các từ khóa so như chữ (kể cả ngày, năm).</summary>
    public List<TuKhoa> Chu => Tu.FindAll(t => t.DoiTuong is null);
    public List<string> CacChu => [.. Chu.Select(t => t.Chu)];

    /// <summary>(nhãn, chuỗi tìm khi bỏ nhãn này) cho các từ khóa được hiểu đặc biệt.</summary>
    public List<(string Nhan, string ConLai)> Nhan() =>
        [.. Tu.Where(t => t.Nhan != "").Select(t => (t.Nhan, string.Join(' ', Tu.Where(x => x != t).Select(x => x.Cum ? $"\"{x.Goc}\"" : x.Goc))))];
}

/// <summary>
/// Tìm hồ sơ theo từ khóa: mã, tiêu đề, ghi chú, mục lục văn bản (M02), ngày, cụm từ, mã phòng / vị trí / hộp.
/// Có dấu hay không dấu đều được; mỗi từ khớp theo ĐẦU TỪ ("anh" khớp "Ánh", không khớp "Khánh"). Nhiều từ thì hồ sơ phải có đủ
/// các từ ở chính hồ sơ, hoặc có MỘT dòng mục lục mà mỗi từ nằm ở dòng đó hoặc ở hồ sơ.
/// Cách làm trên SQL Server: cột tìm kiếm lưu chữ đã bỏ dấu, có ký hiệu DAU chèn trước mỗi đầu từ; chuỗi cần tìm được chèn y như
/// vậy nên phép LIKE thường cũng chỉ khớp ở đầu từ.
/// </summary>
public static partial class TimKiem
{
    public const char DAU = '\u0001';
    public const int TOI_DA_TU = 12;

    [GeneratedRegex("\"([^\"]*)\"|“([^”]*)”|(\\S+)")] private static partial Regex MauCum();
    [GeneratedRegex(@"^([0-9]{1,2})[/.-]([0-9]{1,2})[/.-]([0-9]{4})$")] private static partial Regex MauNgay();
    [GeneratedRegex(@"^([0-9]{1,2})[/.-]([0-9]{4})$")] private static partial Regex MauThang();
    [GeneratedRegex(@"^(19[5-9][0-9]|20[0-9][0-9])$")] private static partial Regex MauNam();
    [GeneratedRegex(@"^[a-z0-9][a-z0-9.-]*[a-z0-9]$")] private static partial Regex CoTheLaMa();

    /// <summary>Chèn DAU trước mỗi đầu từ.</summary>
    public static string DanhDau(string s)
    {
        var ra = new StringBuilder(s.Length + 16);
        for (var i = 0; i < s.Length; i++)
        {
            if (ChuViet.LaChu(s[i]) && (i == 0 || !ChuViet.LaChu(s[i - 1]))) ra.Append(DAU);
            ra.Append(s[i]);
        }
        return ra.ToString();
    }

    public static string BoDanhDau(string s) => s.Replace(DAU.ToString(), "");

    /// <summary>Nội dung cột tìm kiếm: các phần bỏ dấu, nối bằng khoảng trắng, đã đánh dấu đầu từ.</summary>
    public static string TaoCot(params string[] phan) => DanhDau(string.Join(' ', phan.Where(p => p.Length > 0).Select(ChuViet.KhongDau)));

    /// <summary>Chuỗi tìm nằm ở bất kỳ đâu trong từ (không bắt buộc đầu từ).</summary>
    public static string ChuBatKy(string chu) => DanhDau(chu) is { Length: > 0 } s && s[0] == DAU ? s[1..] : DanhDau(chu);

    private static (DateOnly, DateOnly)? NgayCuaTu(string t)
    {
        if (MauNgay().Match(t) is { Success: true } m) return ThoiGianHoSo.KhoangCua($"{m.Groups[1]}/{m.Groups[2]}/{m.Groups[3]}");
        if (MauThang().Match(t) is { Success: true } n) return ThoiGianHoSo.KhoangCua($"{n.Groups[1]}/{n.Groups[2]}");
        return MauNam().IsMatch(t) ? ThoiGianHoSo.KhoangCua(t) : null;
    }

    /// <summary>Tách chuỗi tìm thành từ khóa. db = null: không tra mã phòng / vị trí / hộp.</summary>
    public static PhanTich Tach(string? q, KhoDb? db)
    {
        var kq = new PhanTich();
        foreach (Match m in MauCum().Matches(q ?? ""))
        {
            var cum = !m.Groups[3].Success;
            var goc = (m.Groups[1].Success ? m.Groups[1] : m.Groups[2].Success ? m.Groups[2] : m.Groups[3]).Value.Trim();
            var chu = string.Join(' ', ChuViet.KhongDau(goc).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (chu == "") continue;
            var t = new TuKhoa { Goc = goc, Chu = chu, Cum = cum };
            if (!cum)
            {
                t.Ngay = NgayCuaTu(chu);
                if (t.Ngay is var (a, b) && !MauNam().IsMatch(chu))
                    t.Chu = a == b ? a.ToString("dd'/'MM'/'yyyy") : a.ToString("MM'/'yyyy"); // chữ trong tiêu đề luôn ghi dạng 15/03/2012
                else if (db is not null && t.Ngay is null && CoTheLaMa().IsMatch(chu) && !chu.All(char.IsAsciiDigit))
                {
                    var ma = chu.ToUpperInvariant();
                    t.DoiTuong = (object?)db.DonVi.ThuTuMacDinh().FirstOrDefault(x => x.Ma.ToUpper() == ma)
                        ?? (object?)db.ViTri.FirstOrDefault(x => x.Ma.ToUpper() == ma) ?? db.Hop.FirstOrDefault(x => x.Ma.ToUpper() == ma);
                }
            }
            kq.Tu.Add(t);
            if (kq.Tu.Count >= TOI_DA_TU) break;
        }
        return kq;
    }

    private static Expression<Func<HoSo, bool>> CotHoSo(string chu) { var s = DanhDau(chu); return h => h.TimKiem.Contains(s); }
    public static Expression<Func<HoSo, bool>> CotCongKhai(string chu) { var s = DanhDau(chu); return h => h.TimKiemCongKhai.Contains(s); }
    private static Expression<Func<VanBanHoSo, bool>> CotVanBan(string chu) { var s = DanhDau(chu); return v => v.TimKiem.Contains(s); }
    private static Expression<Func<HoSo, bool>> GiaoNgay((DateOnly Tu, DateOnly Den) n)
    {
        var (bd, kt) = n;
        return h => h.NgayBatDauTim != null && h.NgayBatDauTim <= kt && h.NgayKetThucTim >= bd;
    }

    private static Expression<Func<VanBanHoSo, bool>> VanBanCoTu(TuKhoa t)
    {
        var dk = CotVanBan(t.Chu);
        if (t.Ngay is not var (bd, kt)) return dk;
        return dk.Hoac(v => v.Ngay >= bd && v.Ngay <= kt);
    }

    private static Expression<Func<HoSo, bool>> HoSoCoTu(TuKhoa t)
    {
        var ma = t.Chu.ToUpperInvariant();
        var dk = CotHoSo(t.Chu).Hoac(h => h.LoaiHoSo!.Ma.ToUpper() == ma);
        if (t.Chu.All(char.IsAsciiDigit) && t.Chu.Length < 9 && !MauNam().IsMatch(t.Chu))
        {
            var so = int.Parse(t.Chu);
            dk = dk.Hoac(h => h.HoSoSo == so);
        }
        return t.Ngay is { } n ? dk.Hoac(GiaoNgay(n)) : dk;
    }

    /// <summary>Mỗi từ khóa nằm ở chính dòng mục lục này hoặc ở hồ sơ chứa nó.</summary>
    private static Expression<Func<VanBanHoSo, bool>> DongDuTu(List<TuKhoa> tu) =>
        Ghep.Tat(tu.Select(t => VanBanCoTu(t).Hoac(HoSoCoTu(t).Qua((VanBanHoSo v) => v.HoSo))));

    public static Expression<Func<HoSo, bool>> DieuKienChu(KhoDb db, List<TuKhoa> tu)
    {
        // Dòng mục lục không chứa từ nào thì hồ sơ của nó đã tự khớp ở vế đầu, nên chỉ cần xét các dòng có ít nhất một từ; không có dòng nào
        // như vậy thì bỏ hẳn vế mục lục cho nhẹ.
        var dk = Ghep.Tat(tu.Select(HoSoCoTu));
        var dong = db.VanBanHoSo.Where(Ghep.MotTrong(tu.Select(VanBanCoTu))).Where(DongDuTu(tu));
        return dong.Any() ? dk.Hoac(h => dong.Any(v => v.HoSoId == h.Id)) : dk;
    }

    private static string? CumDayDu(List<TuKhoa> tu) => string.Join(' ', tu.Select(t => t.Chu)) is var c && c.Contains(' ') ? c : null;

    private static Expression<Func<HoSo, bool>> DieuKienLoc(KhoDb db, TuKhoa t)
    {
        if (t.DoiTuong is DonVi d) { var ids = d.DsIdLoc(db); return h => ids.Contains(h.DonViId); }
        if (t.DoiTuong is Hop hop) { var id = hop.Id; return h => h.HopId == id; }
        var vt = ((ViTri)t.DoiTuong!).DsIdCaNhanh(db);
        return h => vt.Contains(h.Hop!.ViTriId) || h.ViTriId != null && vt.Contains(h.ViTriId.Value);
    }

    /// <summary>Lọc hồ sơ theo chuỗi tìm kiếm.</summary>
    public static (IQueryable<HoSo> Q, PhanTich Pt) Loc(KhoDb db, IQueryable<HoSo> q, string? chuoi)
    {
        var pt = Tach(chuoi, db);
        foreach (var t in pt.Tu.Where(t => t.DoiTuong is not null)) q = q.Where(DieuKienLoc(db, t));
        if (pt.Chu.Count > 0) q = q.Where(DieuKienChu(db, pt.Chu));
        return (q, pt);
    }

    /// <summary>Xếp theo điểm: đúng mã &gt; nguyên cụm trong mã/tiêu đề &gt; đủ từ trong mã/tiêu đề &gt; đủ từ trong hồ sơ &gt; mục lục có nguyên
    /// cụm &gt; chỉ khớp nhờ mục lục; cùng điểm thì năm kết thúc mới hơn trước. Không có từ khóa: thứ tự mặc định.</summary>
    public static IQueryable<HoSo> XepHang(KhoDb db, IQueryable<HoSo> q, PhanTich pt, string? chuoi = "")
    {
        var chu = pt.Chu;
        var ma = (chuoi ?? "").Trim();
        if (chu.Count == 0 && ma == "") return q.ThuTuMacDinh();
        var ds = new List<(Expression<Func<HoSo, bool>>, int)>();
        if (ma != "" && !ma.Contains(' ')) { var m = ma.ToUpperInvariant(); ds.Add((h => h.Ma.ToUpper() == m, 1000)); }
        if (chu.Count > 0)
        {
            ds.Add((CotCongKhai(string.Join(' ', pt.CacChu)), 300));
            ds.Add((Ghep.Tat(chu.Select(t => CotCongKhai(t.Chu))), 200));
            ds.Add((Ghep.Tat(chu.Select(t => t.Ngay is { } n ? CotHoSo(t.Chu).Hoac(GiaoNgay(n)) : CotHoSo(t.Chu))), 100));
            if (CumDayDu(chu) is { } cum)
            {
                var dong = db.VanBanHoSo.Where(CotVanBan(cum));
                ds.Add((h => dong.Any(v => v.HoSoId == h.Id), 50));
            }
        }
        return q.OrderByDescending(Ghep.TongDiem(ds)).ThenByDescending(h => h.NamKetThuc)
            .ThenBy(a => a.PhongId == null ? 1 : 0).ThenBy(a => a.Phong!.So).ThenBy(a => a.HoSoSo == null ? 1 : 0).ThenBy(a => a.HoSoSo).ThenBy(a => a.Id);
    }

    /// <summary>Gắn cho từng hồ sơ các dòng mục lục khớp tốt nhất. Dòng có nguyên cụm đã gõ đứng trước, rồi tới dòng chứa nhiều
    /// từ khóa hơn, rồi số thứ tự dòng.</summary>
    public static void GanVanBanKhop(KhoDb db, List<HoSo> dsHoSo, List<TuKhoa> tu, int toiDa = 3)
    {
        foreach (var h in dsHoSo) h.DatVanBanKhop([], 0, 0);
        if (tu.Count == 0 || dsHoSo.Count == 0) return;
        var ids = dsHoSo.Select(h => h.Id).ToList();
        var tong = db.VanBanHoSo.Where(v => ids.Contains(v.HoSoId)).GroupBy(v => v.HoSoId).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var diem = tu.Select(t => (VanBanCoTu(t), 10)).ToList();
        if (CumDayDu(tu) is { } cum) diem.Add((CotVanBan(cum), 1000));
        var khop = db.VanBanHoSo.Where(v => ids.Contains(v.HoSoId)).Where(DongDuTu(tu)).Where(Ghep.MotTrong(tu.Select(VanBanCoTu)))
            .OrderBy(v => v.HoSoId).ThenByDescending(Ghep.TongDiem(diem)).ThenBy(v => v.Stt).ThenBy(v => v.Id).ToList().ToLookup(v => v.HoSoId);
        foreach (var h in dsHoSo) h.DatVanBanKhop([.. khop[h.Id].Take(toiDa)], khop[h.Id].Count(), tong.GetValueOrDefault(h.Id));
    }

    /// <summary>HTML của văn bản với các đoạn khớp đầu từ của cacChu (đã bỏ dấu) bọc trong thẻ mark.</summary>
    public static AnToan ToDam(string? vanBan, IEnumerable<string> cacChu)
    {
        var goc = (vanBan ?? "").Normalize(NormalizationForm.FormC);
        var ds = cacChu.Where(c => c.Length > 0).ToList();
        if (goc == "" || ds.Count == 0) return new(GiaTri.Thoat(goc));
        var boDau = ChuViet.BoDauTungKyTu(goc);
        var vung = new List<(int A, int B)>();
        foreach (var chu in ds)
            for (var i = boDau.IndexOf(chu, StringComparison.Ordinal); i >= 0;)
            {
                if (ChuViet.LaChu(chu[0]) && i > 0 && ChuViet.LaChu(boDau[i - 1])) { i = boDau.IndexOf(chu, i + 1, StringComparison.Ordinal); continue; }
                vung.Add((i, i + chu.Length));
                i = i + chu.Length < boDau.Length ? boDau.IndexOf(chu, i + chu.Length, StringComparison.Ordinal) : -1;
            }
        vung.Sort();
        if (vung.Count == 0) return new(GiaTri.Thoat(goc));
        var gop = new List<(int A, int B)> { vung[0] };
        foreach (var (a, b) in vung.Skip(1))
            if (a <= gop[^1].B) gop[^1] = (gop[^1].A, Math.Max(gop[^1].B, b)); else gop.Add((a, b));
        var ra = new StringBuilder();
        var truoc = 0;
        foreach (var (a, b) in gop)
        {
            ra.Append(GiaTri.Thoat(goc[truoc..a])).Append("<mark>").Append(GiaTri.Thoat(goc[a..b])).Append("</mark>");
            truoc = b;
        }
        return new(ra.Append(GiaTri.Thoat(goc[truoc..])).ToString());
    }
}
