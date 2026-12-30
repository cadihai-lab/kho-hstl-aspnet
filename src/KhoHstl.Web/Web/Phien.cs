using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.Web;

/// <summary>Phiên làm việc: người dùng, thông báo chờ hiện và dữ liệu tạm. Trình duyệt giữ mã ngẫu nhiên trong cookie, CSDL chỉ giữ
/// mã băm. Hết hạn sau PHUT_HET_PHIEN phút không thao tác.</summary>
public sealed class Phien
{
    public const string TEN_COOKIE = "sessionid";
    private readonly KhoDb _db;
    private readonly HttpContext _http;
    private readonly string? _maCu;
    private string? _ma;
    private bool _moi, _doi;
    private DateTime _hetHan;
    private Dictionary<string, string> _duLieu = [];
    public long? NguoiDungId { get; private set; }

    public Phien(KhoDb db, HttpContext http)
    {
        (_db, _http) = (db, http);
        if (http.Request.Cookies[TEN_COOKIE] is not { Length: 64 } ma) return;
        var (bam, luc) = (Bam(ma), Gio.BayGio());
        if (db.PhienDangNhap.AsNoTracking().FirstOrDefault(p => p.MaBam == bam && p.HetHan > luc) is not { } p) return;
        (_ma, _maCu, _hetHan, NguoiDungId) = (ma, ma, p.HetHan, p.NguoiDungId);
        _duLieu = JsonSerializer.Deserialize<Dictionary<string, string>>(p.DuLieu) ?? [];
    }

    private static string Bam(string ma) => Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(ma)));

    /// <summary>Đọc dữ liệu tạm của phiên (null nếu không có).</summary>
    public T? Doc<T>(string ten) => _duLieu.TryGetValue(ten, out var s) ? JsonSerializer.Deserialize<T>(s) : default;
    public bool Co(string ten) => _duLieu.ContainsKey(ten);
    public void Dat<T>(string ten, T v) { _duLieu[ten] = JsonSerializer.Serialize(v); _doi = true; }
    public void Xoa(string ten) { if (_duLieu.Remove(ten)) _doi = true; }

    public void DangNhap(long nguoiDungId)
    {
        // Đăng nhập luôn dùng mã phiên mới, để mã lộ trước đó không dùng được. Dữ liệu tạm của người khác không mang theo.
        if (NguoiDungId is { } cu && cu != nguoiDungId) _duLieu = [];
        (NguoiDungId, _ma, _moi, _doi) = (nguoiDungId, null, true, true);
    }

    public void DangXuat() => (NguoiDungId, _ma, _moi, _doi, _duLieu) = (null, null, true, true, []);

    /// <summary>Đổi mật khẩu: mọi phiên khác của người này hết hiệu lực.</summary>
    public static void XoaPhienKhac(KhoDb db, long nguoiDungId, Phien? giu = null)
    {
        var bam = giu?._ma is { } m ? Bam(m) : "";
        db.PhienDangNhap.Where(p => p.NguoiDungId == nguoiDungId && p.MaBam != bam).ExecuteDelete();
    }

    /// <summary>Ghi phiên vào CSDL và cookie; gọi sau khi giao dịch của trang đã xong, trước khi trả trang.</summary>
    public void Luu()
    {
        var luc = Gio.BayGio();
        var han = luc.AddMinutes(_db.CauHinhChung.PHUT_HET_PHIEN);
        if (_moi && _maCu is not null)
        {
            var cu = Bam(_maCu);
            _db.PhienDangNhap.Where(p => p.MaBam == cu).ExecuteDelete();
        }
        if (NguoiDungId is null && _duLieu.Count == 0)
        {
            if (_maCu is null && _ma is null) return;
            if (_ma is not null) { var b = Bam(_ma); _db.PhienDangNhap.Where(p => p.MaBam == b).ExecuteDelete(); }
            _http.Response.Cookies.Delete(TEN_COOKIE, TuyChon());
            return;
        }
        var json = JsonSerializer.Serialize(_duLieu);
        if (_ma is null)
        {
            _ma = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            _db.Database.ExecuteSql($"INSERT INTO [dbo].[phien_dang_nhap] (ma_bam, nguoi_dung_id, het_han, du_lieu) VALUES ({Bam(_ma)}, {NguoiDungId}, {han}, {json})");
            _http.Response.Cookies.Append(TEN_COOKIE, _ma, TuyChon());
            return;
        }
        if (!_doi && (han - _hetHan).TotalSeconds < 30) return; // vừa gia hạn xong, đỡ ghi CSDL cho mỗi lần bấm
        var bam = Bam(_ma);
        if (_doi) _db.PhienDangNhap.Where(p => p.MaBam == bam).ExecuteUpdate(s => s.SetProperty(p => p.HetHan, han).SetProperty(p => p.DuLieu, json));
        else _db.PhienDangNhap.Where(p => p.MaBam == bam).ExecuteUpdate(s => s.SetProperty(p => p.HetHan, han));
    }

    private CookieOptions TuyChon() => new() { HttpOnly = true, Secure = _http.Request.IsHttps, SameSite = SameSiteMode.Lax, Path = "/" };

    public static int DonHetHan(KhoDb db)
    {
        var luc = Gio.BayGio();
        return db.PhienDangNhap.Where(p => p.HetHan < luc).ExecuteDelete();
    }

    // ---- Thông báo hiện ở trang kế tiếp ----
    public sealed record ThongBao(string Tags, string Chu) { public override string ToString() => Chu; }
    private const string TB = "thong_bao";
    public void ThemThongBao(string loai, string chu)
    {
        var ds = Doc<List<string[]>>(TB) ?? [];
        ds.Add([loai, chu]);
        Dat(TB, ds);
    }
    public List<ThongBao> LayThongBao()
    {
        var ds = Doc<List<string[]>>(TB) ?? [];
        Xoa(TB);
        return [.. ds.Select(x => new ThongBao(x[0], x[1]))];
    }
}
