using System.Collections;
using System.Net.Mime;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.In;
using KhoHstl.NghiepVu;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;

namespace KhoHstl.Web;

/// <summary>Lớp cha của các trang. Bộ lọc YeuCau đã nạp phiên, người dùng và mở giao dịch trước khi vào trang.</summary>
[Controller]
public abstract class TrangWeb : ControllerBase
{
    protected KhoDb Db => Yc.Db;
    protected YeuCau Yc => (YeuCau)HttpContext.Items[typeof(YeuCau)]!;
    protected NguoiDung Nd => Yc.NguoiDung!;
    protected NguoiDung? NdHoacKhach => Yc.NguoiDung;
    protected bool LaGui => HttpMethods.IsPost(Request.Method);
    protected DuLieuGui? Gui => LaGui ? Yc.DuLieu : null;
    protected DuLieuGui Post => Yc.DuLieu;
    protected DuLieuGui Get => Yc.ThamSo;
    protected string LayGet(string ten) => Get.Lay(ten, "").Trim();

    protected ContentResult Ve(string mau, Tui? tui = null, int ma = 200) => Yc.Ve(mau, tui, ma);
    protected string VeChuoi(string mau, Tui? tui = null) => Yc.VeChuoi(mau, tui);
    protected static RedirectResult Den(string url) => new(url);
    protected static RedirectResult Chuyen(string ten, params object?[] ts) => new(DuongDan.Tao(ten, ts));
    protected static string Url_(string ten, params object?[] ts) => DuongDan.Tao(ten, ts);
    protected void BaoXong(string s) => Yc.Phien.ThemThongBao("success", s);
    protected void BaoLoi(string s) => Yc.Phien.ThemThongBao("error", s);
    protected void BaoTin(string s) => Yc.Phien.ThemThongBao("info", s);
    protected void BaoChuY(string s) => Yc.Phien.ThemThongBao("warning", s);
    protected ContentResult TuChoi(string lyDo) => Yc.TuChoi(lyDo);
    protected ContentResult Json_(object? v, int ma = 200) => new() { Content = ChuanHoaJson.GhiThuong(v), ContentType = "application/json", StatusCode = ma };
    protected static ContentResult ChuThuong(string s, int ma = 200) => new() { Content = s, ContentType = "text/plain; charset=utf-8", StatusCode = ma };

    /// <summary>Dòng theo id, hoặc trang 404.</summary>
    protected static T Lay<T>(IQueryable<T> q) where T : class => q.FirstOrDefault() ?? throw new KhongTimThay();
    protected T Lay<T>(long id) where T : class, IThucThe => Db.Set<T>().Find(id) ?? throw new KhongTimThay();

    protected bool CoQuyen(string ma) => Db.CoQuyen(NdHoacKhach, ma);
    protected bool CoQuyen(string ma, long? donViId) => Db.CoQuyen(NdHoacKhach, ma, donViId);
    protected void Ghi(string hanhDong, string doiTuong = "", object? id = null, string moTa = "", object? truoc = null, object? sau = null) =>
        Db.Ghi(hanhDong, NdHoacKhach, doiTuong: doiTuong, doiTuongId: id, moTa: moTa, truoc: truoc, sau: sau);

    public const string KIEU_WORD = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    /// <summary>Dòng nhỏ phía trên tên phòng ở đầu gáy; đơn vị là chi nhánh thì để trống.</summary>
    protected static string TenChiNhanh(DonVi dv) => dv.ChiNhanh() is var cn && cn.Id == dv.Id ? "" : cn.Ten;
    /// <summary>Trang chọn khổ gáy rồi tải tệp Word; dùng chung cho hồ sơ và hộp.</summary>
    protected IActionResult TrangGay(Gay.Loai loai, List<Gay.Nhan> nhan, IEnumerable<long> ids, long? viTri, string doiTuong, int khongMa = 0)
    {
        double Doc(string ten, double macDinh) => LayGet(ten) == "" ? macDinh : double.TryParse(LayGet(ten).Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture, out var x) ? x : 0;
        static string So(double x) => x.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        var (rong, cao, loi) = (Doc("rong", loai.RongMacDinh), Doc("cao", Gay.CAO_MAC_DINH), "");
        if (LayGet("tai") != "")
        {
            try
            {
                var tep = Gay.Tao(nhan, loai, rong, cao);
                var moTa = $"In gáy {So(rong)} x {So(cao)} cm cho {nhan.Count} {loai.Ten}: " + string.Join(", ", nhan.Select(n => n.Ma));
                Ghi(HD.IN_NHAN, doiTuong, moTa: moTa.Length > 500 ? moTa[..500] : moTa);
                return TaiVe(tep, KIEU_WORD, $"Gáy {loai.Ten} {So(rong)} cm.docx");
            }
            catch (LoiNghiepVu e) { loi = e.Message; }
        }
        return Ve("in_gay.html", new()
        {
            ["loai"] = loai.Ten, ["nhan"] = nhan, ["ids"] = ids.ToList(), ["vi_tri"] = viTri, ["khong_ma"] = khongMa, ["loi"] = loi, ["rong"] = So(rong), ["cao"] = So(cao),
            ["rong_min"] = So(loai.RongToiThieu), ["rong_max"] = So(loai.RongToiDa), ["cao_min"] = So(Gay.CAO_TOI_THIEU), ["cao_max"] = So(Gay.CAO_TOI_DA),
        });
    }

    /// <summary>Tệp tải về, đặt tên tiếng Việt được.</summary>
    protected FileContentResult TaiVe(byte[] nd, string kieu, string ten) => File(nd, kieu, ten);
    /// <summary>Tệp mở ngay trong trình duyệt.</summary>
    protected FileContentResult MoXem(byte[] nd, string kieu, string ten)
    {
        var cd = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
        cd.SetHttpFileName(ten);
        Response.Headers.ContentDisposition = cd.ToString();
        return File(nd, kieu);
    }
}

/// <summary>Người chưa đăng nhập, trong mẫu.</summary>
public sealed class KhachXem { public bool IsAuthenticated => false; public string Username => ""; public long? Pk => null; }

/// <summary>Phần "request" mà các mẫu dùng.</summary>
public sealed class YeuCauTrongMau(HttpRequest r, object user)
{
    public string Path => DuongDanGoc(r);
    public string Method => r.Method;
    public object User => user;
    public string GetFullPath() => Path + r.QueryString.Value;
    public Dictionary<string, object?> GET { get; } = r.Query.ToDictionary(x => x.Key, x => (object?)x.Value[^1]);
    public static string DuongDanGoc(HttpRequest r) => r.PathBase + r.Path.ToUriComponent();
}

/// <summary>Trạng thái của một yêu cầu web: phiên, người dùng, dữ liệu gửi, dựng trang.</summary>
public sealed class YeuCau
{
    public required HttpContext Http { get; init; }
    public required KhoDb Db { get; init; }
    public required Phien Phien { get; init; }
    public required BoDungTrang Bo { get; init; }
    public required TrangAttribute Trang { get; init; }
    public NguoiDung? NguoiDung { get; private set; }
    public DuLieuGui DuLieu { get; set; } = DuLieuGui.Rong;
    public DuLieuGui ThamSo { get; init; } = DuLieuGui.Rong;

    public void DatNguoiDung(NguoiDung? nd)
    {
        NguoiDung = nd;
        Db.NguCanh.NguoiDung = nd;
        Http.User = nd is null ? new() : new(new System.Security.Claims.ClaimsIdentity([new("sub", nd.Id.ToString()), new("p", MaDauMatKhau(nd))], "phien"));
    }

    /// <summary>Vào kho thử: dùng bản sao của người dùng ở đó, còn phiên đăng nhập và mã chống giả mạo vẫn theo tài khoản thật.</summary>
    public void VaoKhoThu(string ten)
    {
        var id = NguoiDung!.Id;
        Db.VaoKho(ten);
        Db.NguCanh.NguoiDung = NguoiDung = Db.NguoiDung.Include(x => x.DonVi).First(x => x.Id == id);
    }

    private static string MaDauMatKhau(NguoiDung nd) => nd.Password.Length > 12 ? nd.Password[^12..] : "";

    /// <summary>Trang vừa dựng là một mẫu in: thêm ?word=1 vào đường dẫn thì trả về tệp Word cùng nội dung.</summary>
    public bool LaMauIn { get; private set; }

    public ContentResult Ve(string mau, Tui? tui, int ma)
    {
        var s = VeChuoi(mau, tui);
        if (LaMauIn = In.InWord.LaMauIn(mau)) s = In.InWord.ThemNut(s, Http.Request.PathBase + Http.Request.Path.ToUriComponent() + Http.Request.QueryString.Value);
        return new() { Content = s, ContentType = "text/html; charset=utf-8", StatusCode = ma };
    }

    public string VeChuoi(string mau, Tui? tui)
    {
        var goc = new Tui();
        object nd = NguoiDung is null ? new KhachXem() : NguoiDung;
        goc["request"] = new YeuCauTrongMau(Http.Request, nd);
        goc["user"] = nd;
        List<Phien.ThongBao>? tb = null;
        goc["messages"] = () => tb ??= Phien.LayThongBao();
        AntiforgeryTokenSet? ma = null;
        goc["csrf_token"] = () => (ma ??= Http.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(Http)).RequestToken;
        goc["tep_toi_da_mb"] = Db.CauHinhChung.TEP_TAI_LEN_TOI_DA_MB;
        goc["quyen"] = NguoiDung is null ? new HashSet<string>() : Db.DanhSachMaQuyen(NguoiDung);
        if (NguoiDung is { } u)
        {
            bool? hd = null;
            goc["trong_hoi_dong_xet_huy"] = () => (object?)(hd ??= Db.ThanhVienHoiDong.ThamGia(u.Id).Any());
        }
        goc["thuc_hanh_dang_chay"] = Phien.Doc<Dictionary<string, string>>(BoLocYeuCau.KHOA_THUC_HANH)?.ToDictionary(x => x.Key, x => (object?)x.Value);
        if (QuayLai.Tinh(Trang.Ten, NguoiDung is not null) is { } ql) goc["quay_lai"] = ql;
        if (tui is not null) foreach (var (k, v) in tui) goc[k] = v;
        return Bo.Dung(mau, goc, this);
    }

    public ContentResult TuChoi(string lyDo)
    {
        var d = Http.Request.Path.Value ?? "";
        Db.Ghi(HD.TU_CHOI, NguoiDung, doiTuong: "duong_dan", doiTuongId: d.Length > 64 ? d[..64] : d, moTa: lyDo);
        return Ve("403.html", new() { ["ly_do"] = lyDo }, 403);
    }

    public RedirectResult VeDangNhap() => new(DuongDan.Tao("dang_nhap") + "?next=" + BoLocMau.MaHoa(Http.Request.Path.ToUriComponent() + Http.Request.QueryString.Value, "/"));
}

/// <summary>Chia trang danh sách.</summary>
public sealed class TrangDs<T> : IReadOnlyCollection<T>
{
    public sealed record Bo(int Count, int NumPages);
    private readonly int _co;
    public List<T> ObjectList { get; }
    public int Number { get; }
    public Bo Paginator { get; }
    public int Count => ObjectList.Count;

    /// <summary>so: số trang lấy từ đường dẫn; không phải số thì trang 1, ngoài khoảng thì trang cuối.</summary>
    public TrangDs(IQueryable<T> q, int co, string? so)
    {
        var tong = q.Count();
        var n = Math.Max(1, (tong + co - 1) / co);
        _co = co;
        Paginator = new(tong, n);
        Number = !long.TryParse(string.IsNullOrWhiteSpace(so) ? "1" : so.Trim(), out var i) ? 1 : i < 1 || i > n ? n : (int)i;
        // Xếp thứ tự chỉ trên mã dòng rồi mới lấy đủ cột của một trang: nhanh hơn nhiều so với xếp cả nghìn dòng đủ cột.
        var ids = tong == 0 ? [] : q.Select(x => EF.Property<long>(x!, "Id")).Skip((Number - 1) * co).Take(co).ToList();
        ObjectList = ids.Count == 0 ? [] : [.. q.Where(x => ids.Contains(EF.Property<long>(x!, "Id"))).AsEnumerable().OrderBy(x => ids.IndexOf(MaDong(x)))];
    }

    private static long MaDong(T x) => Convert.ToInt64(x!.GetType().GetProperty("Id")!.GetValue(x)); // T có thể là giao diện chung IThucThe

    public bool HasNext => Number < Paginator.NumPages;
    public bool HasPrevious => Number > 1;
    public int NextPageNumber => Number + 1;
    public int PreviousPageNumber => Number - 1;
    public int StartIndex => Paginator.Count == 0 ? 0 : (Number - 1) * _co + 1;
    public int EndIndex => Number == Paginator.NumPages ? Paginator.Count : Number * _co;
    public IEnumerator<T> GetEnumerator() => ObjectList.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
