using System.Collections;
using System.Reflection;
using System.Text.Json;
using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;

namespace KhoHstl.GiaoDien;

/// <summary>Dữ liệu một biểu mẫu gửi lên (chữ và tệp).</summary>
public sealed class DuLieuGui(IReadOnlyDictionary<string, StringValues> chu, IFormFileCollection? tep = null)
{
    public static readonly DuLieuGui Rong = new(new Dictionary<string, StringValues>());
    public DuLieuGui(IFormCollection f) : this(f.ToDictionary(x => x.Key, x => x.Value), f.Files) { }

    /// <summary>Giá trị cuối cùng của tên này; null nếu không gửi.</summary>
    public string? Lay(string ten) => chu.TryGetValue(ten, out var v) && v.Count > 0 ? v[^1] : null;
    public string Lay(string ten, string macDinh) => Lay(ten) ?? macDinh;
    public List<string> LayHet(string ten) => chu.TryGetValue(ten, out var v) ? [.. v.Select(x => x ?? "")] : [];
    public bool Co(string ten) => chu.ContainsKey(ten);
    public IEnumerable<string> CacTen => chu.Keys;
    public bool CoTep => tep is { Count: > 0 };
    public IFormFile? Tep(string ten) => tep?.GetFile(ten);
    public IReadOnlyList<IFormFile> CacTep(string ten) => tep?.GetFiles(ten) ?? [];
}

/// <summary>
/// Biểu mẫu nhập liệu. Lớp con khai báo ô bằng Them(...), kiểm tra từng ô bằng SachO, kiểm tra chung bằng SachChung.
/// DuLieu = null khi mới mở trang; có dữ liệu thì gọi HopLe() rồi đọc giá trị đã kiểm tra bằng Lay.
/// </summary>
public class Bieu(DuLieuGui? duLieu = null, string tienTo = "") : IEnumerable<O>
{
    private readonly List<O> _o = [];
    private readonly Dictionary<string, List<string>> _loi = [];
    private bool _daKiem;
    protected Dictionary<string, object?> DaSach { get; } = [];
    protected Dictionary<string, object?> KhoiTao { get; } = [];

    public DuLieuGui? DuLieu => duLieu;
    public string TienTo => tienTo;
    public DsLoi NonFieldErrors => new(LoiCuaO(""));
    /// <summary>Lỗi theo tên ô; tên trống là lỗi chung.</summary>
    public Dictionary<string, List<string>> Errors { get { Kiem(); return _loi; } }
    public IEnumerable<string> MoiLoi => Errors.Values.SelectMany(x => x);
    public Dictionary<string, object?> CleanedData => DaSach;
    /// <summary>Để mẫu viết form.fields.ten.</summary>
    public Dictionary<string, object?> Fields => _o.ToDictionary(o => o.Ten, o => (object?)o);

    public T Them<T>(string ten, T o) where T : O
    {
        (o.Ten, o.Bieu) = (ten, this);
        var i = _o.FindIndex(x => x.Ten == ten);
        if (i >= 0) _o[i] = o; else _o.Add(o);
        return o;
    }

    public O? Tim(string ten) => _o.Find(x => x.Ten == ten);
    public O this[string ten] => Tim(ten) ?? throw new KeyNotFoundException($"Biểu mẫu không có ô {ten}");
    public T O<T>(string ten) where T : O => (T)this[ten];
    public void Bo(string ten) => _o.RemoveAll(x => x.Ten == ten);

    /// <summary>Sắp các ô nêu tên lên đầu, còn lại giữ thứ tự.</summary>
    public void SapXep(params string[] ten)
    {
        var moi = ten.Select(Tim).OfType<O>().ToList();
        moi.AddRange(_o.Where(x => !moi.Contains(x)).ToList());
        _o.Clear();
        _o.AddRange(moi);
    }

    /// <summary>Gắn lớp CSS cho mọi ô chưa có lớp riêng.</summary>
    protected void GanLop()
    {
        foreach (var o in _o) if (o.LopMacDinh.Length > 0) o.Attrs.TryAdd("class", o.LopMacDinh);
    }

    public IEnumerator<O> GetEnumerator() => _o.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal object? KhoiTaoCua(O o) => KhoiTao.TryGetValue(o.Ten, out var v) ? v : o.KhoiTao;
    public void DatKhoiTao(string ten, object? v) => KhoiTao[ten] = v;

    internal List<string> LoiCuaO(string ten)
    {
        if (duLieu is null) return [];
        Kiem();
        return _loi.GetValueOrDefault(ten) ?? [];
    }

    public void ThemLoi(string? ten, params string[] loi)
    {
        var t = ten is not null && Tim(ten) is not null ? ten : "";
        if (!_loi.TryGetValue(t, out var ds)) _loi[t] = ds = [];
        ds.AddRange(loi);
        if (t != "") DaSach.Remove(t);
    }

    public bool CoLoi(string ten) => _loi.ContainsKey(ten);

    public bool HopLe()
    {
        if (duLieu is null) return false;
        Kiem();
        return _loi.Count == 0;
    }

    private void Kiem()
    {
        if (_daKiem || duLieu is null) return;
        _daKiem = true;
        foreach (var o in _o.ToList())
        {
            try
            {
                DaSach[o.Ten] = o.Sach(duLieu);
                DaSach[o.Ten] = SachO(o.Ten, DaSach[o.Ten]);
            }
            catch (LoiO e) { ThemLoi(o.Ten, e.Loi); }
        }
        try { SachChung(); }
        catch (LoiO e) { ThemLoi(null, e.Loi); }
        SauKhiSach();
    }

    /// <summary>Kiểm tra, chỉnh giá trị của một ô đã đọc được (ném LoiO nếu sai).</summary>
    protected virtual object? SachO(string ten, object? v) => v;
    /// <summary>Kiểm tra nhiều ô với nhau (ném LoiO cho lỗi chung, hoặc gọi ThemLoi).</summary>
    protected virtual void SachChung() { }
    protected virtual void SauKhiSach() { }

    /// <summary>Giá trị đã kiểm tra; mặc định của kiểu nếu ô có lỗi hoặc trống.</summary>
    public T? Lay<T>(string ten) => DaSach.GetValueOrDefault(ten) is T v ? v : default;
    public string Chu(string ten) => Lay<string>(ten) ?? "";
    public int? So(string ten) => DaSach.GetValueOrDefault(ten) is long n ? checked((int)n) : null;
    public DateOnly? Ngay(string ten) => DaSach.GetValueOrDefault(ten) is DateOnly d ? d : null;
    public bool Co(string ten) => DaSach.GetValueOrDefault(ten) is true;

    public bool DaDoi(string ten) => duLieu is not null && this[ten].DaDoi(duLieu);
    public HashSet<string> CacODaDoi => duLieu is null ? [] : [.. _o.Where(o => o.DaDoi(duLieu)).Select(o => o.Ten)];
}

/// <summary>Quy tắc riêng của một bảng, kiểm tra trước khi lưu. Ném LoiNghiepVu (TheoO: lỗi theo từng ô).</summary>
public interface ICoKiemTra
{
    void KiemTra(KhoDb db);
}

/// <summary>Nhãn, chỉ dẫn, giới hạn của các trường (truong.json).</summary>
public static class TruongDuLieu
{
    public sealed record Truong(string Nhan, string Kieu, string GoiY, bool Trong, bool MacDinh, bool Chon, int? ToiDa, long? Nho, long? Lon);
    private static readonly Dictionary<string, (string Ten, Dictionary<string, Truong> Truong)> Bang = Doc();

    private static Dictionary<string, (string, Dictionary<string, Truong>)> Doc()
    {
        using var s = typeof(TruongDuLieu).Assembly.GetManifestResourceStream("KhoHstl.truong.json")!;
        using var d = JsonDocument.Parse(s);
        return d.RootElement.EnumerateObject().ToDictionary(m => m.Name, m => (m.Value.GetProperty("_").GetString()!,
            m.Value.EnumerateObject().Where(t => t.Name != "_").ToDictionary(t => t.Name, t =>
            {
                string Ch(string k) => t.Value.TryGetProperty(k, out var v) ? v.GetString()! : "";
                bool Co(string k) => t.Value.TryGetProperty(k, out var v) && v.GetBoolean();
                long? So(string k) => t.Value.TryGetProperty(k, out var v) ? v.GetInt64() : null;
                return new Truong(Ch("nhan"), Ch("kieu"), Ch("goi_y"), Co("trong"), Co("mac_dinh"), Co("chon"), (int?)So("toi_da"), So("nho"), So("lon"));
            })));
    }

    public static Truong Lay(Type loai, string ten) => Bang[loai.Name].Truong[ten];
    public static bool Co(Type loai, string ten) => Bang.TryGetValue(loai.Name, out var b) && b.Truong.ContainsKey(ten);
    public static string TenBang(Type loai) => Bang[loai.Name].Ten;
}

/// <summary>Biểu mẫu nhập thẳng vào một dòng của bảng T: ô dựng từ khai báo của trường; hợp lệ thì giá trị đã gán vào DoiTuong.</summary>
public class BieuMoHinh<T> : Bieu where T : class, IThucThe
{
    protected KhoDb Db { get; }
    public T DoiTuong { get; }
    public T Instance => DoiTuong;
    public bool LaMoi { get; }
    private readonly HashSet<string> _truong;
    private readonly Dictionary<PropertyInfo, object> _tep = [];

    public BieuMoHinh(KhoDb db, DuLieuGui? duLieu, T doiTuong, string[] truong, string tienTo = "") : base(duLieu, tienTo)
    {
        (Db, DoiTuong, _truong) = (db, doiTuong, [.. truong]);
        LaMoi = db.Entry(doiTuong).State is EntityState.Detached or EntityState.Added;
        foreach (var t in truong) ThemTruong(t);
    }

    private static PropertyInfo Pi(string ten) => typeof(T).GetProperty(TenGoi.SangCSharp(ten)) ?? throw new InvalidOperationException($"{typeof(T).Name} không có trường {ten}");

    /// <summary>Đổi ô nhiều dòng, ô ngày... : thay ô mặc định nhưng giữ nhãn, chỉ dẫn, bắt buộc, giá trị sẵn có.</summary>
    protected TO Thay<TO>(string ten, TO moi) where TO : O
    {
        var cu = this[ten];
        (moi.Label, moi.HelpText, moi.Required, moi.CoMacDinh) = (cu.Label, cu.HelpText, cu.Required, cu.CoMacDinh);
        return Them(ten, moi);
    }
    protected void ThayDoan(string ten, int dong)
    {
        var cu = (OChu)this[ten];
        Thay(ten, ODoan.Tao("", cu.ToiDa, dong: dong));
    }
    protected void ThayNgay(params string[] ten)
    {
        foreach (var t in ten) Thay(t, ONgay.Tao("", kieu: ((ONgay)this[t]).Kieu));
    }

    private void ThemTruong(string ten)
    {
        var t = TruongDuLieu.Lay(typeof(T), ten);
        var pi = Pi(ten);
        var batBuoc = !t.Trong;
        var laNull = new NullabilityInfoContext().Create(pi).WriteState == NullabilityState.Nullable;
        O o;
        if (t.Chon)
        {
            var ds = (LuaChon)typeof(T).GetNestedType("Cac" + TenGoi.SangCSharp(ten))!.GetField("TatCa")!.GetValue(null)!;
            o = OChon.TuLuaChon(t.Nhan, ds, batBuoc, t.GoiY, nhanTrong: t.Trong || !t.MacDinh ? "---------" : null);
        }
        else o = t.Kieu switch
        {
            "TextField" => ODoan.Tao(t.Nhan, t.ToiDa, batBuoc, t.GoiY),
            "EmailField" => OChu.Tao(t.Nhan, t.ToiDa, batBuoc, t.GoiY, "email"),
            "CharField" => new OChu { Label = t.Nhan, HelpText = t.GoiY, Required = batBuoc, ToiDa = t.ToiDa, TrongLaNull = laNull, Attrs = new ThuocTinh().Voi("maxlength", t.ToiDa) },
            "PositiveIntegerField" or "PositiveSmallIntegerField" => new OSo { Label = t.Nhan, HelpText = t.GoiY, Required = batBuoc, Nho = t.Nho, Lon = t.Lon, Attrs = new ThuocTinh().Voi("min", 0) },
            "BooleanField" => OCheck.Tao(t.Nhan, t.GoiY),
            "DateField" => new ONgay { Label = t.Nhan, HelpText = t.GoiY, Required = batBuoc, KieuO = "text" },
            "TimeField" => new ONgay { Label = t.Nhan, HelpText = t.GoiY, Required = batBuoc, Kieu = "time", KieuO = "text" },
            "DateTimeField" => new ONgay { Label = t.Nhan, HelpText = t.GoiY, Required = batBuoc, Kieu = "datetime-local", KieuO = "text" },
            "ForeignKey" or "OneToOneField" => TaoOBang(pi.PropertyType, t, batBuoc),
            "FileField" => OTep.Tao(t.Nhan, batBuoc, t.GoiY),
            _ => throw new NotSupportedException($"Chưa hỗ trợ kiểu {t.Kieu}"),
        };
        o.CoMacDinh = t.MacDinh;
        Them(ten, o);
        KhoiTao[ten] = t.Kieu is "ForeignKey" or "OneToOneField" ? typeof(T).GetProperty(pi.Name + "Id")!.GetValue(DoiTuong) is { } id && !id.Equals(0L) ? id : null
            : LaMoi && !t.MacDinh && pi.GetValue(DoiTuong) is 0 ? null
            : pi.GetValue(DoiTuong) is { } v && !(LaMoi && v is DateOnly or DateTime or TimeOnly && v.Equals(Activator.CreateInstance(v.GetType()))) ? v : null;
    }

    private OChon TaoOBang(Type loai, TruongDuLieu.Truong t, bool batBuoc) =>
        (OChon)typeof(BieuMoHinh<T>).GetMethod(nameof(TaoOBangChung), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(loai).Invoke(this, [t, batBuoc])!;
    private OChon TaoOBangChung<TB>(TruongDuLieu.Truong t, bool batBuoc) where TB : class, IThucThe =>
        OChon.TuBang(t.Nhan, Db.Set<TB>().ThuTuMacDinh(), null, batBuoc, t.GoiY);

    protected override void SauKhiSach()
    {
        foreach (var ten in _truong)
        {
            if (Tim(ten) is not { } o || !DaSach.TryGetValue(ten, out var v)) continue;
            if (o.CoMacDinh && o.ThieuTrongDuLieu(DuLieu!) && v is null or "") continue;
            Gan(ten, v);
        }
        var bo = _truong.Where(t => Tim(t) is null || CoLoi(t)).ToHashSet();
        try { KiemTraDoiTuong(bo); }
        catch (LoiNghiepVu e)
        {
            if (e.TheoO.Count == 0) ThemLoi(null, e.Message);
            foreach (var (k, l) in e.TheoO) ThemLoi(k, l);
        }
        KiemTraTrung(bo);
    }

    protected virtual void KiemTraDoiTuong(HashSet<string> boQua) => (DoiTuong as ICoKiemTra)?.KiemTra(Db);

    private void Gan(string ten, object? v)
    {
        var pi = Pi(ten);
        if (typeof(IThucThe).IsAssignableFrom(pi.PropertyType))
        {
            var idPi = typeof(T).GetProperty(pi.Name + "Id")!;
            idPi.SetValue(DoiTuong, v is null ? (Nullable.GetUnderlyingType(idPi.PropertyType) is null ? 0L : null) : GiaTri.Lay(v, "pk", out _));
            pi.SetValue(DoiTuong, v);
            return;
        }
        var k = Nullable.GetUnderlyingType(pi.PropertyType) ?? pi.PropertyType;
        if (v is IFormFile || ReferenceEquals(v, OTep.XOA)) { _tep[pi] = v; return; } // chỉ ghi ra đĩa khi biểu mẫu hợp lệ
        if (v is long n && k == typeof(int)) v = checked((int)n);
        if (v is null && pi.PropertyType == typeof(string) && new NullabilityInfoContext().Create(pi).WriteState != NullabilityState.Nullable) v = "";
        pi.SetValue(DoiTuong, v);
    }

    /// <summary>Báo lỗi khi trùng giá trị phải duy nhất.</summary>
    private void KiemTraTrung(HashSet<string> boQua)
    {
        var loai = Db.Model.FindEntityType(typeof(T))!;
        var khoa = loai.FindPrimaryKey()!.Properties[0];
        foreach (var ix in loai.GetIndexes().Where(i => i.IsUnique))
        {
            var ten = ix.Properties.Select(p => { var c = TenGoi.SangCot(p.Name); return p.IsForeignKey() && c.EndsWith("_id") ? c[..^3] : c; }).ToList();
            if (ten.Any(t => !_truong.Contains(t) || boQua.Contains(t))) continue;
            var gt = ix.Properties.Select(p => p.PropertyInfo!.GetValue(DoiTuong)).ToList();
            if (gt.Any(g => g is null)) continue;
            IQueryable<T> q = Db.Set<T>();
            for (var i = 0; i < gt.Count; i++)
            {
                var (n, g) = (ix.Properties[i].Name, gt[i]);
                q = q.Where(BangGiaTri(n, g));
            }
            if (!LaMoi) q = q.Where(KhacKhoa(khoa.Name, (long)khoa.PropertyInfo!.GetValue(DoiTuong)!));
            if (!q.Any()) continue;
            var nhan = ten.Select(t => TruongDuLieu.Lay(typeof(T), t).Nhan).ToList();
            var bang = TruongDuLieu.TenBang(typeof(T));
            if (ten.Count == 1) ThemLoi(ten[0], LoiTrung(ten[0]) ?? $"{bang} có {nhan[0]} đã tồn tại.");
            else ThemLoi(null, $"{bang} với thông tin {string.Join(" và ", nhan)} đã tồn tại");
        }
    }

    protected virtual string? LoiTrung(string ten) => null;

    private static System.Linq.Expressions.Expression<Func<T, bool>> BangGiaTri(string ten, object? v)
    {
        var x = System.Linq.Expressions.Expression.Parameter(typeof(T));
        var p = System.Linq.Expressions.Expression.Property(x, ten);
        return System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(System.Linq.Expressions.Expression.Equal(p,
            System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(v), p.Type)), x);
    }

    private static System.Linq.Expressions.Expression<Func<T, bool>> KhacKhoa(string ten, long id)
    {
        var x = System.Linq.Expressions.Expression.Parameter(typeof(T));
        return System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(System.Linq.Expressions.Expression.NotEqual(
            System.Linq.Expressions.Expression.Property(x, ten), System.Linq.Expressions.Expression.Constant(id)), x);
    }

    /// <summary>Ghi các tệp gửi lên ra đĩa, gán đường dẫn vào dòng. Luu() tự gọi; nơi tự lưu dòng thì gọi trước khi lưu.</summary>
    public T GanTep()
    {
        foreach (var (pi, v) in _tep) pi.SetValue(DoiTuong, v is IFormFile f ? TepLuu.Luu(f, $"{typeof(T).Name}.{pi.Name}") : "");
        _tep.Clear();
        return DoiTuong;
    }

    /// <summary>Lưu dòng đã hợp lệ (thêm mới hoặc sửa).</summary>
    public virtual T Luu()
    {
        GanTep();
        if (Db.Entry(DoiTuong).State == EntityState.Detached) Db.Add(DoiTuong);
        Db.SaveChanges();
        return DoiTuong;
    }
}

/// <summary>Các lỗi chung của biểu mẫu: lặp qua được, viết thẳng {{ form.non_field_errors }} thì ra danh sách như bản cũ, không có lỗi thì không ra gì.</summary>
public sealed class DsLoi(IEnumerable<string> ds) : List<string>(ds), ICoHtml
{
    public string Html => Count == 0 ? "" : "<ul class=\"errorlist nonfield\">" + string.Concat(this.Select(x => $"<li>{GiaTri.Thoat(x)}</li>")) + "</ul>";
}
