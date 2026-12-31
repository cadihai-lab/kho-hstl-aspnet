using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KhoHstl.GiaoDien;

/// <summary>
/// Dựng trang HTML từ các mẫu trong thư mục Mau (cú pháp {{ biến|bộ_lọc }}, {% if %}, {% for %}, {% include %}, {% extends %}...).
/// Mẫu giữ nguyên như bản cũ nên màn hình giống hệt; sửa giao diện là sửa tệp trong Mau. Mọi giá trị in ra đều được thoát HTML,
/// trừ kiểu AnToan.
/// </summary>
public sealed partial class BoDungTrang(string thuMuc, bool nhoMau = true)
{
    private readonly ConcurrentDictionary<string, MauTrang> _mau = new();

    /// <summary>Thẻ riêng của ứng dụng trả về một giá trị, dùng được dạng {% the a b as ten %}.</summary>
    public Dictionary<string, Func<NguCanhMau, object?[], object?>> The { get; } = [];
    public Dictionary<string, Func<object?, object?, object?>> BoLoc { get; } = BoLocMau.MacDinh();
    public Func<string, object?[], string> TaoDuongDan { get; set; } = (t, _) => throw new InvalidOperationException($"Chưa cấu hình đường dẫn {t}");
    public Func<string, string> TepTinh { get; set; } = t => "/static/" + t;

    public string Dung(string ten, Tui duLieu, object? yeuCau = null)
    {
        var ra = new StringBuilder(16384);
        var c = new NguCanhMau(this, duLieu);
        c.BoNho["yeu_cau"] = yeuCau;
        Dung(ten, c, ra);
        return ra.ToString();
    }

    internal void Dung(string ten, NguCanhMau c, StringBuilder ra) => LayMau(ten).Ghi(c, ra);

    internal MauTrang LayMau(string ten)
    {
        if (nhoMau && _mau.TryGetValue(ten, out var m)) return m;
        var goc = Path.GetFullPath(thuMuc);
        var tep = Path.GetFullPath(Path.Combine(goc, ten));
        if (!tep.StartsWith(goc + Path.DirectorySeparatorChar)) throw new InvalidOperationException($"Mẫu nằm ngoài thư mục: {ten}");
        return _mau[ten] = new BoDoc(this, ten, File.ReadAllText(tep)).Doc();
    }

    public MauTrang DocMau(string noiDung, string ten = "(chuỗi)") => new BoDoc(this, ten, noiDung).Doc();

    [GeneratedRegex(@"\{%.*?%\}|\{\{.*?\}\}|\{#.*?#\}")]
    internal static partial Regex MauThe();
}

public sealed class NguCanhMau(BoDungTrang bo, Tui goc)
{
    private readonly List<Dictionary<string, object?>> _lop = [goc];
    public BoDungTrang Bo { get; } = bo;
    /// <summary>Chỗ nhớ dùng chung trong một lần dựng trang.</summary>
    public Dictionary<string, object?> BoNho { get; private init; } = [];
    internal Dictionary<string, List<List<Nut>>> Khoi { get; set; } = [];

    public object? this[string ten]
    {
        get
        {
            for (var i = _lop.Count - 1; i >= 0; i--)
                if (_lop[i].TryGetValue(ten, out var v)) return v is Func<object?> f ? _lop[i][ten] = f() : v;
            return null;
        }
        set => _lop[^1][ten] = value;
    }

    public bool Co(string ten) => _lop.Exists(l => l.ContainsKey(ten));
    internal void Vao(Dictionary<string, object?>? d = null) => _lop.Add(d ?? []);
    internal void Ra() => _lop.RemoveAt(_lop.Count - 1);
}

public abstract class Nut
{
    internal abstract void Ghi(NguCanhMau c, StringBuilder ra);
    internal static void GhiHet(List<Nut> ds, NguCanhMau c, StringBuilder ra) { foreach (var n in ds) n.Ghi(c, ra); }
}

public sealed class MauTrang(string ten, List<Nut> nut, BieuThuc? cha, Dictionary<string, List<Nut>> khoi)
{
    public string Ten => ten;

    internal void Ghi(NguCanhMau c, StringBuilder ra)
    {
        foreach (var (t, n) in khoi)
        {
            if (!c.Khoi.TryGetValue(t, out var ds)) c.Khoi[t] = ds = [];
            ds.Add(n);
        }
        if (cha is null) Nut.GhiHet(nut, c, ra);
        else c.Bo.LayMau(GiaTri.Chu(cha.Tinh(c))).Ghi(c, ra);
    }
}

internal sealed class NutChu(string s) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra) => ra.Append(s);
}

internal sealed class NutBien(BieuThuc b) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        var v = b.Tinh(c, out var thay);
        if (thay) ra.Append(GiaTri.Html(v));
    }
}

internal sealed class NutNeu(List<(DieuKien? Dk, List<Nut> Nut)> nhanh) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        foreach (var (dk, nut) in nhanh)
            if (dk is null || dk.Dung(c)) { GhiHet(nut, c, ra); return; }
    }
}

internal sealed class NutLap(string[] bien, BieuThuc ds, List<Nut> nut, List<Nut> khiTrong) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        var v = GiaTri.DuyetQua(ds.Tinh(c)).ToList();
        if (v.Count == 0) { GhiHet(khiTrong, c, ra); return; }
        var cha = c["forloop"];
        c.Vao();
        for (var i = 0; i < v.Count; i++)
        {
            c["forloop"] = new Tui
            {
                ["counter"] = i + 1, ["counter0"] = i, ["revcounter"] = v.Count - i, ["first"] = i == 0, ["last"] = i == v.Count - 1,
                ["parentloop"] = cha,
            };
            if (bien.Length == 1) c[bien[0]] = v[i];
            else
            {
                var phan = GiaTri.DuyetQua(v[i]).ToList();
                if (phan.Count != bien.Length) throw new InvalidOperationException($"Cần {bien.Length} giá trị, có {phan.Count}");
                for (var j = 0; j < bien.Length; j++) c[bien[j]] = phan[j];
            }
            GhiHet(nut, c, ra);
        }
        c.Ra();
    }
}

internal sealed class NutKhoi(string ten) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        c.Vao();
        GhiHet(c.Khoi[ten][0], c, ra); // khối của mẫu con được đăng ký trước mẫu cha
        c.Ra();
    }
}

internal sealed class NutChen(BieuThuc ten, List<(string, BieuThuc)> kem, bool chi) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        var d = new Dictionary<string, object?>();
        foreach (var (t, b) in kem) d[t] = b.Tinh(c);
        var khoiCu = c.Khoi;
        c.Khoi = [];
        if (chi) c.Bo.Dung(GiaTri.Chu(ten.Tinh(c)), new NguCanhMau(c.Bo, new Tui(d)) { }, ra);
        else
        {
            c.Vao(d);
            c.Bo.Dung(GiaTri.Chu(ten.Tinh(c)), c, ra);
            c.Ra();
        }
        c.Khoi = khoiCu;
    }
}

internal sealed class NutVoi(List<(string, BieuThuc)> kem, List<Nut> nut) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        c.Vao(kem.ToDictionary(k => k.Item1, k => k.Item2.Tinh(c)));
        GhiHet(nut, c, ra);
        c.Ra();
    }
}

internal sealed class NutTinh(Func<NguCanhMau, object?> f, string? gan) : Nut
{
    internal override void Ghi(NguCanhMau c, StringBuilder ra)
    {
        var v = f(c);
        if (gan is null) ra.Append(GiaTri.Html(v));
        else c[gan] = v;
    }
}

/// <summary>Biến và chuỗi bộ lọc: hs.don_vi.ten|default:"–"|upper.</summary>
public sealed class BieuThuc
{
    private static readonly object KhongThay = new();
    private readonly Func<NguCanhMau, object?> _goc;
    private readonly List<(string Ten, Func<object?, object?, object?> Loc, BieuThuc? Ts)> _loc = [];
    private readonly string _chu;

    public BieuThuc(string s, BoDungTrang bo)
    {
        _chu = s;
        var phan = Tach(s, '|');
        _goc = Goc(phan[0]);
        foreach (var p in phan.Skip(1))
        {
            var k = p.IndexOf(':');
            var ten = (k < 0 ? p : p[..k]).Trim();
            if (!bo.BoLoc.TryGetValue(ten, out var f)) throw new InvalidOperationException($"Không có bộ lọc {ten} trong \"{s}\"");
            _loc.Add((ten, f, k < 0 ? null : new BieuThuc(p[(k + 1)..], bo)));
        }
    }

    internal static List<string> Tach(string s, char ngan)
    {
        var ra = new List<string>();
        var bd = 0;
        char nhay = '\0';
        for (var i = 0; i < s.Length; i++)
        {
            if (nhay != '\0') { if (s[i] == nhay) nhay = '\0'; }
            else if (s[i] is '"' or '\'') nhay = s[i];
            else if (ngan == ' ' ? char.IsWhiteSpace(s[i]) : s[i] == ngan) { if (ngan != ' ' || i > bd) ra.Add(s[bd..i]); bd = i + 1; }
        }
        if (ngan != ' ' || bd < s.Length) ra.Add(s[bd..]);
        return ra;
    }

    private static Func<NguCanhMau, object?> Goc(string s)
    {
        s = s.Trim();
        if (s.Length == 0) throw new InvalidOperationException("Biểu thức trống");
        if (s[0] is '"' or '\'') { var v = new AnToan(s[1..^1]); return _ => v; }
        if (long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n)) return _ => n;
        if (s is "True" or "False" or "None") { object? v = s == "None" ? null : s == "True"; return _ => v; }
        var p = s.Split('.');
        if (p.Any(x => !System.Text.RegularExpressions.Regex.IsMatch(x, @"^\w+$"))) throw new InvalidOperationException($"Biểu thức không hợp lệ: {s}");
        return c =>
        {
            if (!c.Co(p[0])) return KhongThay;
            var v = c[p[0]];
            for (var i = 1; i < p.Length; i++)
            {
                v = GiaTri.Lay(v, p[i], out var thay);
                if (!thay) return KhongThay;
            }
            return v;
        };
    }

    public object? Tinh(NguCanhMau c) => Tinh(c, out _);

    /// <summary>thay = false khi biến không tồn tại (in ra chuỗi trống, khác với None in ra "None").</summary>
    public object? Tinh(NguCanhMau c, out bool thay)
    {
        try
        {
            var v = _goc(c);
            thay = !ReferenceEquals(v, KhongThay);
            if (!thay)
            {
                v = null;
                if (_loc.Count == 0) return null;
                v = "";
                thay = true;
            }
            foreach (var (_, f, ts) in _loc) v = f(v, ts?.Tinh(c));
            return v;
        }
        catch (Exception e) when (e is not LoiMau) { throw new LoiMau($"Lỗi khi tính \"{_chu}\": {e.InnerException?.Message ?? e.Message}", e); }
    }

    /// <summary>Giá trị dùng trong điều kiện: biến không có thì là None, không qua bộ lọc.</summary>
    internal object? TinhDieuKien(NguCanhMau c)
    {
        var v = _goc(c);
        if (ReferenceEquals(v, KhongThay)) v = null;
        foreach (var (_, f, ts) in _loc) v = f(v, ts?.Tinh(c));
        return v;
    }
}

public sealed class LoiMau(string s, Exception? e = null) : Exception(s, e);

/// <summary>Điều kiện của {% if %}: or, and, not, in, not in, ==, !=, &lt;, &gt;, &lt;=, &gt;=, is, is not.</summary>
internal sealed class DieuKien
{
    private readonly List<string> _tu;
    private readonly BoDungTrang _bo;
    private int _i;
    private readonly Func<NguCanhMau, object?> _f;

    public DieuKien(string s, BoDungTrang bo)
    {
        (_tu, _bo) = (BieuThuc.Tach(s, ' '), bo);
        _f = Hoac();
        if (_i != _tu.Count) throw new LoiMau($"Điều kiện không hợp lệ: {s}");
    }

    public bool Dung(NguCanhMau c) => GiaTri.Dung(_f(c));

    private bool La(string t) { if (_i < _tu.Count && _tu[_i] == t) { _i++; return true; } return false; }

    private Func<NguCanhMau, object?> Hoac()
    {
        var a = Va();
        while (La("or")) { var (x, y) = (a, Va()); a = c => { var v = x(c); return GiaTri.Dung(v) ? v : y(c); }; }
        return a;
    }

    private Func<NguCanhMau, object?> Va()
    {
        var a = Khong();
        while (La("and")) { var (x, y) = (a, Khong()); a = c => { var v = x(c); return GiaTri.Dung(v) ? y(c) : v; }; }
        return a;
    }

    private Func<NguCanhMau, object?> Khong()
    {
        if (!La("not")) return SoSanh();
        var x = Khong();
        return c => !GiaTri.Dung(x(c));
    }

    private Func<NguCanhMau, object?> SoSanh()
    {
        var a = GiaTriDon();
        while (_i < _tu.Count)
        {
            var (x, t) = (a, _tu[_i]);
            if (t is not ("==" or "!=" or "<" or ">" or "<=" or ">=" or "in" or "is") && !(t == "not" && _i + 1 < _tu.Count && _tu[_i + 1] == "in")) break;
            _i++;
            if (t == "not") { _i++; t = "not in"; }
            if (t == "is" && La("not")) t = "is not";
            var y = GiaTriDon();
            a = t switch
            {
                "==" => c => GiaTri.Bang(x(c), y(c)),
                "!=" => c => !GiaTri.Bang(x(c), y(c)),
                "in" => c => GiaTri.Trong(x(c), y(c)),
                "not in" => c => y(c) is { } d && !GiaTri.Trong(x(c), d),
                "is" => c => x(c) is var p && y(c) is var q && (p is null ? q is null : q is not null && GiaTri.Bang(p, q)),
                "is not" => c => x(c) is var p && y(c) is var q && !(p is null ? q is null : q is not null && GiaTri.Bang(p, q)),
                "<" => c => GiaTri.So(x(c), y(c)) < 0,
                ">" => c => GiaTri.So(x(c), y(c)) > 0,
                "<=" => c => GiaTri.So(x(c), y(c)) <= 0,
                _ => c => GiaTri.So(x(c), y(c)) >= 0,
            };
        }
        return a;
    }

    private Func<NguCanhMau, object?> GiaTriDon()
    {
        if (_i >= _tu.Count) throw new LoiMau("Điều kiện thiếu vế");
        return new BieuThuc(_tu[_i++], _bo).TinhDieuKien;
    }
}

/// <summary>Đọc chữ của mẫu thành cây nút.</summary>
internal sealed class BoDoc
{
    private readonly BoDungTrang _bo;
    private readonly string _ten;
    private readonly List<string> _manh = [];
    private readonly Dictionary<string, List<Nut>> _khoi = [];
    private int _i;
    private BieuThuc? _cha;

    public BoDoc(BoDungTrang bo, string ten, string s)
    {
        (_bo, _ten) = (bo, ten);
        var cuoi = 0;
        foreach (Match m in BoDungTrang.MauThe().Matches(s))
        {
            if (m.Index > cuoi) _manh.Add(s[cuoi..m.Index]);
            _manh.Add("\0" + m.Value);
            cuoi = m.Index + m.Length;
        }
        if (cuoi < s.Length) _manh.Add(s[cuoi..]);
    }

    public MauTrang Doc()
    {
        try
        {
            var nut = DocToi(out _);
            return new MauTrang(_ten, nut, _cha, _khoi);
        }
        catch (Exception e) when (e is not LoiMau || !e.Message.StartsWith("Mẫu ")) { throw new LoiMau($"Mẫu {_ten}: {e.Message}", e); }
    }

    private List<Nut> DocToi(out string dung, params string[] ketThuc)
    {
        var ra = new List<Nut>();
        while (_i < _manh.Count)
        {
            var m = _manh[_i++];
            if (m[0] != '\0') { ra.Add(new NutChu(m)); continue; }
            var nd = m[3..^2].Trim();
            if (m[2] == '#') continue;
            if (m[2] == '{') { ra.Add(new NutBien(new BieuThuc(nd, _bo))); continue; }
            var ten = nd.Split(' ', 2)[0];
            if (ketThuc.Contains(ten)) { dung = nd; return ra; }
            var ts = nd.Length > ten.Length ? nd[ten.Length..].Trim() : "";
            if (DocThe(ten, ts) is { } n) ra.Add(n);
        }
        if (ketThuc.Length > 0) throw new LoiMau($"thiếu {string.Join(" hoặc ", ketThuc)}");
        dung = "";
        return ra;
    }

    private Nut? DocThe(string ten, string ts)
    {
        switch (ten)
        {
            case "load": return null;
            case "comment":
                while (_i < _manh.Count && !Regex.IsMatch(_manh[_i++], @"^\0\{%\s*endcomment")) { }
                return null;
            case "extends": _cha = new BieuThuc(ts, _bo); return null;
            case "block":
                _khoi[ts] = DocToi(out _, "endblock");
                return new NutKhoi(ts);
            case "if":
            {
                var nhanh = new List<(DieuKien?, List<Nut>)>();
                DieuKien? dk = new(ts, _bo);
                while (true)
                {
                    var nut = DocToi(out var dung, "elif", "else", "endif");
                    nhanh.Add((dk, nut));
                    if (dung == "endif") return new NutNeu(nhanh);
                    dk = dung == "else" ? null : new DieuKien(dung[4..], _bo);
                }
            }
            case "for":
            {
                var k = ts.IndexOf(" in ", StringComparison.Ordinal);
                var bien = ts[..k].Split(',', StringSplitOptions.TrimEntries);
                var nut = DocToi(out var dung, "empty", "endfor");
                return new NutLap(bien, new BieuThuc(ts[(k + 4)..], _bo), nut, dung == "empty" ? DocToi(out _, "endfor") : []);
            }
            case "with": return new NutVoi(DocKem(BieuThuc.Tach(ts, ' ')), DocToi(out _, "endwith"));
            case "include":
            {
                var p = BieuThuc.Tach(ts, ' ');
                var chi = p.Remove("only");
                return new NutChen(new BieuThuc(p[0], _bo), p.Count > 1 ? DocKem(p[2..]) : [], chi);
            }
            case "regroup":
            {
                var p = BieuThuc.Tach(ts, ' '); // ds by truong as ten
                var (ds, truong) = (new BieuThuc(p[0], _bo), p[2].Split('.'));
                return new NutTinh(c => NhomLai(GiaTri.DuyetQua(ds.Tinh(c)), truong), p[4]);
            }
            case "now": { var mau = ts.Trim('"', '\''); return new NutTinh(_ => DinhDangNgay.Ghi(Gio.BayGio(), mau), null); }
            case "csrf_token":
                return new NutTinh(c => new AnToan($"<input type=\"hidden\" name=\"csrfmiddlewaretoken\" value=\"{GiaTri.Html(c["csrf_token"] ?? "")}\">"), null);
        }
        var q = BieuThuc.Tach(ts, ' ');
        string? gan = null;
        if (q.Count >= 2 && q[^2] == "as") { gan = q[^1]; q.RemoveRange(q.Count - 2, 2); }
        var bt = q.Select(x => new BieuThuc(x, _bo)).ToArray();
        if (ten == "static") return new NutTinh(c => _bo.TepTinh(GiaTri.Chu(bt[0].Tinh(c))), gan);
        if (ten == "url") return new NutTinh(c => _bo.TaoDuongDan(GiaTri.Chu(bt[0].Tinh(c)), [.. bt.Skip(1).Select(b => b.Tinh(c))]), gan);
        if (_bo.The.TryGetValue(ten, out var f)) return new NutTinh(c => f(c, [.. bt.Select(b => b.Tinh(c))]), gan);
        throw new LoiMau($"không có thẻ {ten}");
    }

    private List<(string, BieuThuc)> DocKem(List<string> p) =>
        [.. p.Select(x => { var k = x.IndexOf('='); return (x[..k], new BieuThuc(x[(k + 1)..], _bo)); })];

    private static List<object?> NhomLai(IEnumerable<object?> ds, string[] truong)
    {
        var ra = new List<object?>();
        List<object?>? nhom = null;
        object? khoaCu = null;
        foreach (var x in ds)
        {
            var k = truong.Aggregate(x, (v, t) => GiaTri.Lay(v, t, out _));
            if (nhom is null || !GiaTri.Bang(k, khoaCu)) ra.Add(new Tui { ["grouper"] = khoaCu = k, ["list"] = nhom = [] });
            nhom.Add(x);
        }
        return ra;
    }
}
