using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;

namespace KhoHstl.GiaoDien;

/// <summary>Kiểu tự biết cách viết ra HTML trong mẫu.</summary>
public interface ICoHtml
{
    string Html { get; }
}

/// <summary>Dữ liệu nhập ở một ô không hợp lệ.</summary>
public sealed class LoiO(params string[] loi) : Exception(string.Join(" ", loi))
{
    public string[] Loi => loi;
}

/// <summary>Thuộc tính HTML của ô nhập, giữ thứ tự khai báo. Giá trị true: chỉ ghi tên; false: bỏ qua.</summary>
public sealed class ThuocTinh : Dictionary<string, object?>
{
    public ThuocTinh() { }
    public ThuocTinh(ThuocTinh goc) : base(goc) { }
    public ThuocTinh Voi(string ten, object? v) { this[ten] = v; return this; }

    public string Ghi()
    {
        var s = new StringBuilder();
        foreach (var (k, v) in this)
            if (v is not false) s.Append(' ').Append(k).Append(v is true ? "" : $"=\"{GiaTri.Thoat(GiaTri.Chu(v))}\"");
        return s.ToString();
    }
}

/// <summary>Một ô của biểu mẫu: nhãn, cách hiện, cách đọc dữ liệu gửi lên. Trong mẫu: {{ f }}, {{ f.label }}, {{ f.errors }}...</summary>
public abstract class O : ICoHtml
{
    public const string BAT_BUOC = "Trường này là bắt buộc.";

    public string Ten { get; internal set; } = "";
    public string Label { get; set; } = "";
    public object HelpText { get; set; } = "";
    public bool Required { get; set; } = true;
    public object? KhoiTao { get; set; }
    public ThuocTinh Attrs { get; init; } = [];
    public abstract string InputType { get; }
    public Dictionary<string, string> ThongBao { get; init; } = [];
    /// <summary>Kiểm tra thêm sau khi đọc được giá trị (chỉ chạy khi ô có dữ liệu).</summary>
    public List<Action<object>> KiemTra { get; init; } = [];
    internal bool CoMacDinh { get; set; }

    internal Bieu Bieu { get; set; } = null!;
    public O Field => this;
    public O Widget => this;
    public string HtmlName => Bieu.TienTo.Length > 0 ? $"{Bieu.TienTo}-{Ten}" : Ten;
    public string IdForLabel => NhieuO ? "" : "id_" + HtmlName;
    public List<string> Errors => Bieu.LoiCuaO(Ten);
    protected virtual bool NhieuO => false;
    internal virtual string LopMacDinh => "form-control";

    /// <summary>Giá trị thô lấy từ dữ liệu gửi lên.</summary>
    internal virtual object? DocTho(DuLieuGui d) => d.Lay(HtmlName);
    internal virtual bool ThieuTrongDuLieu(DuLieuGui d) => !d.Co(HtmlName);

    /// <summary>Giá trị đang hiện trong ô.</summary>
    public object? Value() => Bieu.DuLieu is { } d ? GiaTriKhiGui(d) : KhoiTaoThat();
    protected virtual object? GiaTriKhiGui(DuLieuGui d) => DocTho(d);
    internal object? KhoiTaoThat() => Bieu.KhoiTaoCua(this);

    internal object? Sach(DuLieuGui d)
    {
        var v = Doc(DocTho(d));
        if (Trong(v))
        {
            if (Required) throw new LoiO(ThongBao.GetValueOrDefault("required", BAT_BUOC));
            return v;
        }
        foreach (var k in KiemTra) k(v!);
        return v;
    }

    /// <summary>Đổi giá trị thô ra kiểu của ô; ném LoiO nếu không đọc được.</summary>
    protected abstract object? Doc(object? tho);
    protected static bool Trong(object? v) => v is null or "" || v is System.Collections.ICollection { Count: 0 };

    /// <summary>Người dùng có đổi giá trị so với lúc mở biểu mẫu không.</summary>
    internal virtual bool DaDoi(DuLieuGui d)
    {
        try { return (GhiChu(Doc(DocTho(d))) ?? "") != (GhiChu(KhoiTaoThat()) ?? ""); }
        catch (LoiO) { return true; }
    }

    /// <summary>Giá trị ghi trong thuộc tính value; null khi để trống.</summary>
    protected virtual string? GhiChu(object? v) => v is null or "" ? null : GiaTri.Chu(v);

    protected virtual bool CoRequired => true;
    protected ThuocTinh ThuocTinhDu(bool coId = true)
    {
        var a = new ThuocTinh(Attrs);
        if (Required && CoRequired) a["required"] = true;
        if (Errors.Count > 0) a["aria-invalid"] = "true";
        if (!NhieuO)
        {
            var mo = new List<string>();
            if (GiaTri.Dung(HelpText)) mo.Add($"id_{HtmlName}_helptext");
            if (Errors.Count > 0) mo.Add($"id_{HtmlName}_error");
            if (mo.Count > 0) a["aria-describedby"] = string.Join(' ', mo);
        }
        if (coId) a.TryAdd("id", "id_" + HtmlName);
        return a;
    }

    public virtual string Html
    {
        get
        {
            var v = GhiChu(Value());
            return $"<input type=\"{InputType}\" name=\"{HtmlName}\"{(v is null ? "" : $" value=\"{GiaTri.Thoat(v)}\"")}{ThuocTinhDu().Ghi()}>";
        }
    }

    public override string ToString() => Html;
}

public class OChu : O
{
    public override string InputType => Kieu;
    public string Kieu { get; init; } = "text";
    public bool CatTrang { get; init; } = true;
    public int? ToiDa { get; init; }
    /// <summary>Cột cho phép NULL: ô trống lưu NULL thay vì chuỗi rỗng.</summary>
    public bool TrongLaNull { get; init; }

    public static OChu Tao(string nhan, int? toiDa = null, bool batBuoc = true, object? goiY = null, string kieu = "text", bool catTrang = true)
    {
        var o = new OChu { Label = nhan, ToiDa = toiDa, Required = batBuoc, HelpText = goiY ?? "", Kieu = kieu, CatTrang = catTrang };
        if (toiDa is { } n) o.Attrs["maxlength"] = n;
        return o;
    }

    protected override object? Doc(object? tho)
    {
        var s = tho as string ?? "";
        if (CatTrang) s = s.Trim();
        if (s.Contains('\0')) throw new LoiO("Null characters are not allowed.");
        if (s == "") return TrongLaNull ? null : "";
        var dai = GiaTri.DoDai(s);
        if (ToiDa is { } n && dai > n) throw new LoiO($"Giá trị này chỉ có tối đa {n} kí tự (hiện có {dai})");
        if (Kieu == "email" && !ThuDienTu.HopLe(s)) throw new LoiO("Nhập địa chỉ email.");
        return s;
    }

    protected override string? GhiChu(object? v) => Kieu == "password" ? null : base.GhiChu(v);
}

internal static partial class ThuDienTu
{
    [GeneratedRegex(@"^[-!#$%&'*+/=?^_`{}|~0-9A-Za-z]+(\.[-!#$%&'*+/=?^_`{}|~0-9A-Za-z]+)*@((?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z][A-Za-z0-9-]{0,61}[A-Za-z0-9]|localhost)\z")]
    private static partial Regex Mau();
    public static bool HopLe(string s) => s.Length <= 320 && Mau().IsMatch(s);
}

/// <summary>Ô nhiều dòng.</summary>
public sealed class ODoan : OChu
{
    public override string InputType => "";

    public static ODoan Tao(string nhan, int? toiDa = null, bool batBuoc = true, object? goiY = null, int? dong = null)
    {
        var o = new ODoan { Label = nhan, ToiDa = toiDa, Required = batBuoc, HelpText = goiY ?? "" };
        o.Attrs["cols"] = "40";
        o.Attrs["rows"] = dong?.ToString(CultureInfo.InvariantCulture) ?? "10";
        if (toiDa is { } n) o.Attrs["maxlength"] = n;
        return o;
    }

    public override string Html => $"<textarea name=\"{HtmlName}\"{ThuocTinhDu().Ghi()}>\n{GiaTri.Thoat(GhiChu(Value()) ?? "")}</textarea>";
}

public sealed class OSo : O
{
    public override string InputType => "number";
    public long? Nho { get; set; }
    public long? Lon { get; set; }

    public static OSo Tao(string nhan, bool batBuoc = true, object? goiY = null, long? nho = null, long? lon = null)
    {
        var o = new OSo { Label = nhan, Required = batBuoc, HelpText = goiY ?? "", Nho = nho, Lon = lon };
        if (nho is { } a) o.Attrs["min"] = a;
        if (lon is { } b) o.Attrs["max"] = b;
        return o;
    }

    protected override object? Doc(object? tho)
    {
        var s = (tho as string ?? "").Trim();
        if (s == "") return null;
        s = Regex.Replace(s, @"\.0*\s*$", "");
        if (!long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n)) throw new LoiO("Nhập một số tổng thể.");
        if (n < Nho) throw new LoiO($"Đảm bảo giá trị này lớn hơn hoặc bằng với {Nho} .");
        if (n > Lon) throw new LoiO($"Đảm bảo giá trị này là nhỏ hơn hoặc bằng với {Lon} .");
        return n;
    }
}

public sealed class ONgay : O
{
    public override string InputType => KieuO ?? Kieu;
    /// <summary>date, time hoặc datetime-local.</summary>
    public string Kieu { get; init; } = "date";
    /// <summary>Kiểu ô trên trang nếu khác Kieu (ví dụ "text").</summary>
    public string? KieuO { get; init; }
    private string Mau => Kieu switch { "time" => "HH:mm", "datetime-local" => "yyyy-MM-ddTHH:mm", _ => "yyyy-MM-dd" };

    public static ONgay Tao(string nhan, bool batBuoc = true, object? goiY = null, string kieu = "date") =>
        new ONgay { Label = nhan, Required = batBuoc, HelpText = goiY ?? "", Kieu = kieu };

    protected override string? GhiChu(object? v) => v switch
    {
        DateTime d => Gio.DiaPhuong(d).ToString(Mau, CultureInfo.InvariantCulture),
        DateOnly d => d.ToString(Mau, CultureInfo.InvariantCulture),
        TimeOnly d => d.ToString(Mau, CultureInfo.InvariantCulture),
        _ => base.GhiChu(v),
    };

    private static readonly string[] MauNgay = ["yyyy-M-d", "M/d/yyyy", "M/d/yy"];
    private static readonly string[] MauGio = ["H:m:s", "H:m:s.FFFFFF", "H:m"];
    private static readonly string[] MauNgayGio = [.. from n in MauNgay from g in MauGio from k in new[] { " ", "'T'" } select n + k + g, "yyyy-M-d"];

    protected override object? Doc(object? tho)
    {
        var s = (tho as string ?? "").Trim();
        if (s == "") return null;
        const DateTimeStyles k = DateTimeStyles.None;
        var c = CultureInfo.InvariantCulture;
        return Kieu switch
        {
            "time" => TimeOnly.TryParseExact(s, MauGio, c, k, out var g) ? g : throw new LoiO("Nhập một thời gian hợp lệ."),
            "datetime-local" => DateTime.TryParseExact(s, MauNgayGio, c, k, out var dt) ? Gio.SangUtc(dt) : throw new LoiO("Nhập một ngày/thời gian hợp lệ."),
            _ => DateOnly.TryParseExact(s, MauNgay, c, k, out var d) ? d : throw new LoiO("Nhập một ngày hợp lệ."),
        };
    }
}

public sealed class OCheck : O
{
    public override string InputType => "checkbox";
    internal override string LopMacDinh => "form-check-input";
    public static OCheck Tao(string nhan, object? goiY = null) => new() { Label = nhan, Required = false, HelpText = goiY ?? "" };
    internal override object? DocTho(DuLieuGui d) => d.Lay(HtmlName) is { } s && s is not ("False" or "false");
    internal override bool ThieuTrongDuLieu(DuLieuGui d) => false;
    protected override object? Doc(object? tho) => tho is true;
    public override string Html
    {
        get
        {
            var a = ThuocTinhDu();
            if (Value() is true) a["checked"] = true;
            return $"<input type=\"checkbox\" name=\"{HtmlName}\"{a.Ghi()}>";
        }
    }
}

/// <summary>Danh sách chọn. GiaTri là đối tượng (hoặc mã) trả về khi chọn.</summary>
public class OChon : O
{
    public sealed record Muc(string Ma, string Nhan, object? GiaTri);

    public override string InputType => Kieu;
    /// <summary>select, radio hoặc checkbox (nhiều lựa chọn).</summary>
    public string Kieu { get; init; } = "select";
    internal override string LopMacDinh => Kieu switch { "select" => "form-select", "checkbox" => "", _ => "form-control" };
    protected override bool NhieuO => Kieu != "select";
    public bool Nhieu => Kieu == "checkbox";
    public bool TheoBang { get; init; }
    private Lazy<List<Muc>> _ds = new(() => []);
    public List<Muc> Ds { get => _ds.Value; set => _ds = new(value); }
    /// <summary>Dòng trống đầu danh sách; null là không có.</summary>
    public string? NhanTrong { get; set; } = "---------";

    public static OChon TuLuaChon(string nhan, IEnumerable<(string Ma, string Nhan)> ds, bool batBuoc = true, object? goiY = null, string kieu = "select", string? nhanTrong = null) =>
        new() { Label = nhan, Required = batBuoc, HelpText = goiY ?? "", Kieu = kieu, NhanTrong = nhanTrong, Ds = [.. ds.Select(x => new Muc(x.Ma, x.Nhan, x.Ma))] };

    public static OChon TuBang<T>(string nhan, IQueryable<T>? ds = null, Func<T, string>? nhanMuc = null, bool batBuoc = true, object? goiY = null) where T : class, IThucThe
    {
        var o = new OChon { Label = nhan, Required = batBuoc, HelpText = goiY ?? "", TheoBang = true };
        if (ds is not null) o.Nguon(ds, nhanMuc);
        return o;
    }

    public void Nguon<T>(IEnumerable<T> ds, Func<T, string>? nhan = null) where T : class, IThucThe =>
        _ds = new(() => [.. ds.Select(x => new Muc(GiaTri.Chu(GiaTri.Lay(x, "pk", out _)), nhan is null ? x.ToString()! : nhan(x), x))]);

    internal override object? DocTho(DuLieuGui d) => Nhieu ? d.LayHet(HtmlName) : d.Lay(HtmlName);
    internal override bool ThieuTrongDuLieu(DuLieuGui d) => !Nhieu && base.ThieuTrongDuLieu(d);

    protected override object? Doc(object? tho)
    {
        if (Nhieu)
        {
            var ra = new List<object?>();
            foreach (var m in (List<string>)tho!)
                ra.Add((Ds.Find(x => x.Ma == m) ?? throw new LoiO($"Hãy chọn một lựa chọn hợp lệ. {m} không phải là một trong các lựa chọn khả thi.")).GiaTri);
            return ra;
        }
        var s = tho as string;
        if (string.IsNullOrEmpty(s)) return TheoBang ? null : "";
        return (Ds.Find(x => x.Ma == s) ?? throw new LoiO(TheoBang
            ? "Hãy chọn một lựa chọn hợp lệ. Lựa chọn đó không phải là một trong các lựa chọn khả thi."
            : $"Hãy chọn một lựa chọn hợp lệ. {s} không phải là một trong các lựa chọn khả thi.")).GiaTri;
    }

    protected override string? GhiChu(object? v) => v is IThucThe ? GiaTri.Chu(GiaTri.Lay(v, "pk", out _)) : base.GhiChu(v);

    private IEnumerable<(string Ma, string Nhan)> CacMuc()
    {
        // Ô bắt buộc đã có giá trị sẵn thì không cần dòng trống.
        var trong = NhanTrong is not null && !(TheoBang && Required && KhoiTao is not null);
        var ds = Ds.Select(x => (x.Ma, x.Nhan));
        return trong ? ds.Prepend(("", NhanTrong!)) : ds;
    }

    protected override bool CoRequired => Kieu != "checkbox" && (Kieu == "radio" || CacMuc().FirstOrDefault() is { Ma: "" });

    private HashSet<string> DangChon() => Value() switch
    {
        System.Collections.IEnumerable l and not string => [.. l.Cast<object?>().Select(x => GhiChu(x) ?? "")],
        var v => [GhiChu(v) ?? ""],
    };

    public override string Html
    {
        get
        {
            if (Kieu != "select") return $"<div id=\"id_{HtmlName}\"{(Attrs.TryGetValue("class", out var c) ? $" class=\"{c}\"" : "")}>{string.Concat(CacO().Select(x => $"<div>\n    <label for=\"{x.IdForLabel}\">{x.Tag.Html} {GiaTri.Thoat(x.ChoiceLabel)}</label></div>"))}\n</div>";
            var chon = DangChon();
            var s = new StringBuilder($"<select name=\"{HtmlName}\"{ThuocTinhDu().Ghi()}>");
            foreach (var (ma, nhan) in CacMuc())
                s.Append($"\n  <option value=\"{GiaTri.Thoat(ma)}\"{(chon.Contains(ma) ? " selected" : "")}>{GiaTri.Thoat(nhan)}</option>\n");
            return s.Append("\n</select>").ToString();
        }
    }

    public sealed record OCon(AnToan Tag, string IdForLabel, string ChoiceLabel);

    /// <summary>Từng nút chọn riêng (radio, checkbox), dùng khi mẫu lặp qua ô.</summary>
    public List<OCon> CacO()
    {
        var chon = DangChon();
        return [.. CacMuc().Select((m, i) =>
        {
            var a = ThuocTinhDu(false);
            var id = $"id_{HtmlName}_{i}";
            a["id"] = id;
            if (chon.Contains(m.Ma)) a["checked"] = true;
            return new OCon(new AnToan($"<input type=\"{Kieu}\" name=\"{HtmlName}\" value=\"{GiaTri.Thoat(m.Ma)}\"{a.Ghi()}>"), id, m.Nhan);
        })];
    }
}

/// <summary>Tệp gửi lên. Giá trị là IFormFile; để trống khi sửa thì giữ tệp cũ (null).</summary>
public sealed class OTep : O
{
    public override string InputType => "file";
    /// <summary>Cho phép đánh dấu xóa tệp đang có.</summary>
    public static readonly object XOA = new();

    public static OTep Tao(string nhan, bool batBuoc = true, object? goiY = null) => new() { Label = nhan, Required = batBuoc, HelpText = goiY ?? "" };

    internal override object? DocTho(DuLieuGui d) => d.Tep(HtmlName) ?? (!Required && d.Lay(HtmlName + "-clear") is not null ? XOA : null);
    internal override bool ThieuTrongDuLieu(DuLieuGui d) => DocTho(d) is null;
    protected override object? GiaTriKhiGui(DuLieuGui d) => DocTho(d) ?? KhoiTaoThat();
    protected override bool CoRequired => KhoiTaoThat() is null or "";
    internal override bool DaDoi(DuLieuGui d) => DocTho(d) is not null;

    protected override object? Doc(object? tho)
    {
        if (tho is null) return KhoiTaoThat() is string { Length: > 0 } cu ? cu : null;
        if (tho is not IFormFile f) return tho;
        if (f.FileName.Length == 0) throw new LoiO("Không có tập tin nào được gửi. Hãy kiểm tra kiểu mã hóa của biểu mẫu.");
        if (f.Length == 0) throw new LoiO("Tập tin được gửi là rỗng.");
        return f;
    }

    public override string Html
    {
        get
        {
            var o = $"<input type=\"file\" name=\"{HtmlName}\"{ThuocTinhDu().Ghi()}>";
            if (KhoiTaoThat() is not string { Length: > 0 } cu) return "\n" + o;
            var t = GiaTri.Thoat(cu);
            var xoa = Required ? "" : $"\n<input type=\"checkbox\" name=\"{HtmlName}-clear\" id=\"{HtmlName}-clear_id\">\n<label for=\"{HtmlName}-clear_id\">Xóa</label>";
            return $"Hiện nay: <a href=\"/{BoLocMau.MaHoa(cu, "/~")}\">{t}</a>{xoa}<br>\nThay đổi:\n{o}";
        }
    }
}
