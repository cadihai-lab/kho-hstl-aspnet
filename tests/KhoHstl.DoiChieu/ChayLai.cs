using System.Data;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.Lenh;
using KhoHstl.NenTang;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KhoHstl.DoiChieu;

public sealed class ChayLai
{
    private readonly string _thuMuc, _ketNoi;
    private readonly List<string> _loc = [];
    private readonly bool _chiTiet;
    private readonly string? _xem;
    private readonly int _phan, _soPhan = 1;
    private readonly SqlConnection _sql;
    private readonly SortedDictionary<string, List<ChuyenDuLieu.Cot>> _bang;
    private readonly HashSet<string> _coTrigger = [];
    private readonly Dictionary<string, string> _dang = [];
    private TestServer _may = null!;
    private static readonly GhiLoi Loi = new();

    public ChayLai(string[] args)
    {
        _thuMuc = args[0];
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] == "--chi-tiet") _chiTiet = true;
            else if (args[i] == "--xem") _xem = args[++i];
            else if (args[i] == "--phan") { var p = args[++i].Split('/'); (_phan, _soPhan) = (int.Parse(p[0]), int.Parse(p[1])); }
            else _loc.Add(args[i]);
        }
        _ketNoi = Environment.GetEnvironmentVariable("KHO_THU_KET_NOI") ?? throw new InvalidOperationException("Thiếu KHO_THU_KET_NOI");
        if (_soPhan > 1) _ketNoi = Regex.Replace(_ketNoi, "Database=([^;]+)", $"Database=$1_{_phan}");
        // Web chạy bằng tài khoản bị giới hạn quyền như trên máy chủ thật (tạo sẵn login kho_web trên SQL Server thử).
        CauHinh.Chung = new CauHinh { MAT_KHAU_TAM = "", KET_NOI = Regex.Replace(_ketNoi, "User Id=sa;Password=[^;]+", "User Id=kho_web;Password=Thu-Nghiem-2026!"), THU_MUC_KHOA = Path.GetTempPath() + "khoa-thu", THU_MUC_TEP = Path.Combine(Path.GetTempPath(), "tep-thu-" + _phan) };
        foreach (var t in new[] { "KET_NOI", "THU_MUC_KHOA", "THU_MUC_TEP", "MAT_KHAU_TAM" }) Environment.SetEnvironmentVariable("KhoHstl__" + t, (string)typeof(CauHinh).GetProperty(t)!.GetValue(CauHinh.Chung)!);
        // Xếp chữ theo mã như CSDL của bộ kiểm thử bản cũ (bản thật xếp theo tiếng Việt).
        using (var db = new KhoDb(KhoDbFactory.CauHinhKetNoi(_ketNoi).AddInterceptors(new DoiBangMa()).Options)) { CaiDatCsdl.NangCap(db); CaiDatCsdl.CapQuyen(db, "kho_web"); _bang = ChuyenDuLieu.CacBang(db); }
        _sql = new SqlConnection(_ketNoi);
        _sql.Open();
        using var c = new SqlCommand("SELECT DISTINCT OBJECT_NAME(parent_id) FROM sys.triggers WHERE parent_id > 0", _sql);
        using var r = c.ExecuteReader();
        while (r.Read()) _coTrigger.Add(r.GetString(0));
    }

    private sealed class DoiBangMa : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
    {
        public override Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> NonQueryExecuting(System.Data.Common.DbCommand c, Microsoft.EntityFrameworkCore.Diagnostics.CommandEventData e, Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> r)
        {
            c.CommandText = c.CommandText.Replace("Vietnamese_100_CS_AS", "Latin1_General_100_BIN2");
            return r;
        }
    }

    /// <summary>Thân yêu cầu như trên IIS: chỉ đọc bất đồng bộ, không tua lại được.</summary>
    private sealed class ChiDocBatDongBo(byte[] b) : Stream
    {
        private readonly MemoryStream _trong = new(b);
        private static InvalidOperationException Loi() => new("Đọc thân yêu cầu đồng bộ: IIS từ chối");
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw Loi();
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken c) => Task.FromResult(_trong.Read(buffer, offset, count));
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken c = default) => new(_trong.Read(buffer.Span));
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
    }

    private sealed class ChoQua : IAntiforgery
    {
        public static bool Kiem;
        private static readonly AntiforgeryTokenSet Bo = new("X", "X", "csrfmiddlewaretoken", "X-CSRFToken");
        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext c) => Bo;
        public AntiforgeryTokenSet GetTokens(HttpContext c) => Bo;
        public Task<bool> IsRequestValidAsync(HttpContext c) => Task.FromResult(!Kiem);
        public Task ValidateRequestAsync(HttpContext c) => Task.CompletedTask;
        public void SetCookieTokenAndHeader(HttpContext c) { }
    }

    private sealed class GhiLoi : ILoggerProvider, ILogger
    {
        public readonly List<string> Ds = [];
        public ILogger CreateLogger(string ten) => this;
        public void Dispose() { }
        public IDisposable? BeginScope<T>(T s) where T : notnull => null;
        public bool IsEnabled(LogLevel l) => l >= LogLevel.Error;
        public void Log<T>(LogLevel l, EventId id, T s, Exception? e, Func<T, Exception?, string> f)
        {
            if (l >= LogLevel.Error && e is not null) Ds.Add(e.ToString());
        }
    }

    private byte[] Kho(string ma) => File.ReadAllBytes(Path.Combine(_thuMuc, "kho", ma));

    public int Chay()
    {
        var app = UngDung.Tao([], b =>
        {
            b.WebHost.UseTestServer();
            b.Services.AddSingleton<IAntiforgery, ChoQua>();
            // Dịch vụ dọn phiên chạy theo giờ thật, còn phiên thử mang giờ lúc ghi: để chạy thì phiên của lượt đầu có lúc bị xóa giữa chừng.
            b.Services.Remove(b.Services.Single(s => s.ImplementationType == typeof(DonDep)));
            b.Logging.ClearProviders().AddProvider(Loi);
        });
        app.StartAsync().Wait();
        _may = app.GetTestServer();
        _may.BaseAddress = new("http://testserver");

        var ds = Directory.GetFiles(_thuMuc, "*.json").Order(StringComparer.Ordinal).ToList();
        if (_xem is not null) ds = [.. ds.Where(f => Path.GetFileName(f).StartsWith(_xem))];
        if (_loc.Count > 0) ds = [.. ds.Where(f => _loc.Any(l => Path.GetFileName(f).Contains(l)))];
        ds = [.. ds.Where((_, i) => i * _soPhan / ds.Count == _phan)];
        int dat = 0, sai = 0, chua = 0;
        var chuaLam = new Dictionary<string, int>();
        foreach (var f in ds)
        {
            List<string> khac;
            var ten = Path.GetFileNameWithoutExtension(f);
            using var d = JsonDocument.Parse(File.ReadAllBytes(f));
            if (d.RootElement.GetProperty("truoc").ValueKind == JsonValueKind.Null) continue;
            string? trang = null;
            Loi.Ds.Clear();
            try { khac = Mot(d.RootElement, out trang); }
            catch (Exception e) { khac = ["  LỖI CÔNG CỤ: " + e.Message + string.Concat(e.StackTrace!.Split((char)10).Where(l => l.Contains("DoiChieu")).Take(3))]; _dang.Clear(); }
            if (trang is null && khac.Count > 0 && khac[0] == "chưa có") { chua++; var k = d.RootElement.GetProperty("duong_dan").GetString()!; k = Regex.Replace(k, "[0-9]+", "N"); chuaLam[k] = chuaLam.GetValueOrDefault(k) + 1; continue; }
            if (khac.Count == 0) { dat++; continue; }
            sai++;
            if (sai <= 40 || _chiTiet)
            {
                Console.WriteLine($"✗ {ten}: {d.RootElement.GetProperty("pt").GetString()} {d.RootElement.GetProperty("duong_dan").GetString()}?{d.RootElement.GetProperty("tham_so").GetString()}");
                foreach (var l in khac.Take(_chiTiet ? 200 : 8)) Console.WriteLine(l);
                foreach (var l in Loi.Ds.Take(1)) Console.WriteLine("  " + string.Join("\n  ", l.Split('\n').Where(x => !x.Contains("Microsoft.") && !x.Contains("End of stack") && !x.Contains("System.R") && !x.Contains("UngDung") && !x.Contains("lambda_method")).Take(_chiTiet ? 40 : 6).Select(x => x.Replace("/home/user/kho-hstl-aspnet/src/KhoHstl.Web/", ""))));
            }
        }
        foreach (var (k, n) in chuaLam.OrderByDescending(x => x.Value).Take(_chiTiet ? 200 : 15)) Console.WriteLine($"  chưa có trang: {k} ({n})");
        Console.WriteLine($"Đạt {dat}, sai {sai}, chưa có trang {chua} / {ds.Count}");
        return sai + chua == 0 ? 0 : 1;
    }

    private List<string> Mot(JsonElement y, out string? trang)
    {
        NapDuLieu(y.GetProperty("truoc"));
        NapTep(y.GetProperty("tep"));
        foreach (var p in y.GetProperty("cai_dat").EnumerateObject())
        {
            var pi = typeof(CauHinh).GetProperty(p.Name)!;
            pi.SetValue(CauHinh.Chung, pi.PropertyType == typeof(int) ? p.Value.GetInt32() : p.Value.ValueKind == JsonValueKind.Array ? string.Join(',', p.Value.EnumerateArray().Select(x => x.GetString())) : p.Value.GetString());
        }
        var luc = DateTime.Parse(y.GetProperty("luc").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var dau = DateTime.UtcNow;
        Gio.DongHo = () => luc + (DateTime.UtcNow - dau);
        ChoQua.Kiem = y.GetProperty("chong_gia_mao").GetBoolean();

        var ma = DatPhien(y.GetProperty("phien"), luc, y.TryGetProperty("cookie", out var ck) && ck.TryGetProperty("messages", out var tb) ? tb.GetString() : null);
        var truoc = MaKiem();
        var duong = y.GetProperty("duong_dan").GetString()!;
        trang = GiaoDien.DuongDan.TimTen(duong);
        var than = y.GetProperty("than").GetString() is { } t ? Kho(t) : [];
        // Trợ lý: bộ nhận giọng nói giả như bản cũ khi ghi lại; mã xác nhận xếp hồ sơ của bản cũ đổi sang mã của bản mới.
        var pt = y.GetProperty("phep_thu").GetString()!;
        KhoHstl.TroLy.Giong.SanSang = () => pt.EndsWith("NgheTest.test_nhan_dang");
        KhoHstl.TroLy.Giong.NhanDang = _ => "hồ sơ năm hai nghìn mười ba";
        if (y.GetProperty("stt").GetInt32() == 1) KhoHstl.TroLy.GioiHan.Xoa();
        if (duong == "/tro-ly/xep/" && Regex.Match(Encoding.UTF8.GetString(than), "\"ma\": \"([A-Za-z0-9_-]+):([A-Za-z0-9]+):[A-Za-z0-9_-]{20,}\"") is { Success: true } mx)
        {
            var g = mx.Groups[1].Value;
            using var nd = JsonDocument.Parse(Convert.FromBase64String(g.Replace('-', '+').Replace('_', '/').PadRight((g.Length + 3) / 4 * 4, '=')));
            var e = nd.RootElement;
            than = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { ma = KhoHstl.Trang.TroLyTrang.TaoMa(_may.Services, new(e.GetProperty("u").GetInt64(), e.GetProperty("h").GetInt64(), e.GetProperty("k").GetString()!, e.GetProperty("n").GetInt64(), luc)) }));
        }
        HttpContext Goi(string duong, string? thamSo) => _may.SendAsync(c =>
        {
            var r = c.Request;
            r.Scheme = "http";
            r.Host = new("testserver");
            r.Method = y.GetProperty("pt").GetString()!;
            r.Path = PathString.FromUriComponent(Uri.EscapeDataString(duong).Replace("%2F", "/"));
            r.QueryString = thamSo is { Length: > 0 } ? new("?" + thamSo) : default;
            if (y.GetProperty("kieu").GetString() is { Length: > 0 } k) r.ContentType = k;
            foreach (var h in y.GetProperty("dau").EnumerateObject()) r.Headers[h.Name[5..].Replace('_', '-')] = h.Value.GetString();
            r.Body = new ChiDocBatDongBo(than); // như IIS và Kestrel: đọc đồng bộ là lỗi
            r.ContentLength = than.Length;
            r.Headers.Cookie = ma is null ? "" : $"{Phien.TEN_COOKIE}={ma}";
            c.Connection.RemoteIpAddress = IPAddress.TryParse(y.GetProperty("ip").GetString(), out var ip) ? ip : null;
        }).GetAwaiter().GetResult();
        static byte[] Doc(HttpContext c)
        {
            using var ms = new MemoryStream();
            c.Response.Body.CopyTo(ms);
            return ms.ToArray();
        }
        var q = y.GetProperty("tham_so").GetString();
        var ctx = Goi(duong, q);
        var tra = Doc(ctx);
        if (Environment.GetEnvironmentVariable("KHO_THU_WORD") is { } thuMucWord && ctx.Response.StatusCode == 200 && trang is not null) LuuWord(thuMucWord, trang, tra, Goi, Doc, duong, q);
        Gio.DongHo = null;

        var khac = new List<string>();
        var maCu = y.GetProperty("ma").GetInt32();
        if (ctx.Response.StatusCode == 404 && maCu != 404 && !_coTrang(trang)) { trang = null; return ["chưa có"]; }
        if (ctx.Response.StatusCode != maCu) khac.Add($"  mã trả về: cũ {maCu}, mới {ctx.Response.StatusCode}");
        var den = ctx.Response.Headers.Location.ToString();
        var denCu = y.GetProperty("den").GetString()!;
        if (BoMa(den) != BoMa(denCu)) khac.Add($"  chuyển đến: cũ {denCu}, mới {den}");
        var kemCu = y.GetProperty("kem").GetString()!;
        var kem = ctx.Response.Headers.ContentDisposition.ToString();
        if (TenTep(kemCu) != TenTep(kem)) khac.Add($"  tên tệp: cũ {kemCu}, mới {kem}");
        khac.AddRange(SoNoiDung(Kho(y.GetProperty("tra").GetString()!), tra, y.GetProperty("loai").GetString()!, ctx.Response.ContentType ?? "", maCu, trang is not null && KhongXep.Contains(trang)));
        if (!khac.Any(k => k.StartsWith("  mã trả về"))) khac.AddRange(SoDuLieu(y.GetProperty("truoc"), y.GetProperty("sau"), truoc));
        khac.AddRange(SoThongBao(y, ctx));
        if (_xem is not null) { File.WriteAllBytes("/tmp/cu.html", Kho(y.GetProperty("tra").GetString()!)); File.WriteAllBytes("/tmp/moi.html", tra); }
        return khac;
    }

    /// <summary>Với biến KHO_THU_WORD=thư mục: mỗi trang in được tải thêm bản Word (?word=1), trang nhãn thì tải thêm gáy; tệp hỏng hoặc sai cấu trúc là báo lỗi.</summary>
    private static void LuuWord(string thuMuc, string trang, byte[] html, Func<string, string?, HttpContext> goi, Func<HttpContext, byte[]> doc, string duong, string? q)
    {
        var them = new List<(string Ten, string Duong, string Q)>();
        if (Encoding.UTF8.GetString(html).Contains("word=1\"")) them.Add((trang, duong, q + "&word=1"));
        if (trang == "ho_so_nhan_qr") them.AddRange([("gay_ho_so_3", "/ho-so/gay/", q + "&tai=1"), ("gay_ho_so_5", "/ho-so/gay/", q + "&tai=1&rong=5"), ("gay_ho_so_2", "/ho-so/gay/", q + "&tai=1&rong=2")]);
        if (trang == "hop_nhan") them.AddRange([("gay_hop_7", "/kho/hop/gay/", q + "&tai=1"), ("gay_hop_10", "/kho/hop/gay/", q + "&tai=1&rong=10")]);
        foreach (var (ten, d, ts) in them)
        {
            var c = goi(d, ts);
            var tep = doc(c);
            if (c.Response.StatusCode != 200 || c.Response.ContentType?.Contains("wordprocessingml") != true) { Console.WriteLine($"WORD LỖI {ten} {d}?{ts}: {c.Response.StatusCode} {c.Response.ContentType}"); continue; }
            using var w = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(new MemoryStream(tep), false);
            var loi = new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(w).Take(3).Select(e => e.Description).ToList();
            if (loi.Count > 0) Console.WriteLine($"WORD SAI {ten}: {string.Join(" | ", loi)}");
            Directory.CreateDirectory(thuMuc);
            var i = 1;
            while (File.Exists($"{thuMuc}/{ten}.{i}.docx")) i++;
            File.WriteAllBytes($"{thuMuc}/{ten}.{i}.docx", tep);
        }
    }

    private static readonly HashSet<string> TrangDaCo = [.. typeof(TrangWeb).Assembly.GetTypes().SelectMany(t => t.GetMethods()).SelectMany(m => m.GetCustomAttributes(typeof(TrangAttribute), false)).Cast<TrangAttribute>().Select(a => a.Ten)];
    private static bool _coTrang(string? ten) => ten is not null && TrangDaCo.Contains(ten);

    private static string TenTep(string s)
    {
        var m = Regex.Match(s, @"filename\*=(?:UTF-8|utf-8)''([^;]+)");
        var kieu = s.Split(';')[0].Trim();
        return kieu + "|" + (m.Success ? Uri.UnescapeDataString(m.Groups[1].Value) : Regex.Match(s, "filename=\"?([^\";]*)").Groups[1].Value);
    }

    /// <summary>Trang mà bản cũ không quy định thứ tự dòng (câu truy vấn có đếm làm mất thứ tự mặc định): chỉ so nội dung các dòng.</summary>
    private static readonly HashSet<string> KhongXep = ["danh_muc_ds"];

    private static List<string> SoNoiDung(byte[] cu, byte[] moi, string loaiCu, string loaiMoi, int ma, bool khongXep)
    {
        if (ma is 302 or 404 or 500 or 400 && loaiCu.StartsWith("text/html") && ma != 400) return [];
        if (loaiCu.Split(';')[0] != loaiMoi.Split(';')[0]) return [$"  loại nội dung: cũ {loaiCu}, mới {loaiMoi}"];
        if (loaiCu.StartsWith("text/html"))
        {
            var (a, b) = (ChuanHoa.Html(Encoding.UTF8.GetString(cu)), ChuanHoa.Html(Encoding.UTF8.GetString(moi)));
            if (khongXep) { a.Sort(StringComparer.Ordinal); b.Sort(StringComparer.Ordinal); }
            return ChuanHoa.Khac(a, b);
        }
        if (loaiCu.StartsWith("application/json"))
        {
            static string J(byte[] x) => Regex.Replace(ChuanHoaJson.Ghi(ChuanHoaJson.Doc(Encoding.UTF8.GetString(x))), "\"xac_nhan\":\\s*\"[^\"]+\"", "\"xac_nhan\":\"MA\"");
            var (a, b) = (J(cu), J(moi));
            return a == b ? [] : ChuanHoa.Khac([.. Regex.Split(a, "(?<=,)")], [.. Regex.Split(b, "(?<=,)")]);
        }
        if (loaiCu.Contains("spreadsheet")) return ChuanHoa.Khac(BangTinh.Doc(cu), BangTinh.Doc(moi));
        return cu.AsSpan().SequenceEqual(moi) ? [] : [$"  nội dung {loaiCu} khác nhau ({cu.Length} / {moi.Length} byte): {Cat(cu)} ≠ {Cat(moi)}"];
    }

    private static string Cat(byte[] b) => Encoding.UTF8.GetString(b[..Math.Min(80, b.Length)]).ReplaceLineEndings("⏎");

    private List<string> SoThongBao(JsonElement y, HttpContext ctx)
    {
        if (ctx.Response.StatusCode is not (301 or 302)) return [];
        var cu = y.GetProperty("thong_bao").EnumerateArray().Select(x => x[0].GetString() + ": " + x[1].GetString()).ToList();
        // Bản cũ ghi riêng thông báo mới; thông báo còn chờ từ lần trước nằm trong cookie.
        if (_cho is not null) cu.InsertRange(0, JsonSerializer.Deserialize<List<string[]>>(_cho)!.Select(x => x[0] + ": " + x[1]));
        var moi = new List<string>();
        using (var c = new SqlCommand("SELECT du_lieu FROM phien_dang_nhap", _sql))
        using (var r = c.ExecuteReader())
            while (r.Read())
                if (JsonSerializer.Deserialize<Dictionary<string, string>>(r.GetString(0))!.TryGetValue("thong_bao", out var tb))
                    moi.AddRange(JsonSerializer.Deserialize<List<string[]>>(tb)!.Select(x => x[0] + ": " + x[1]));
        return cu.SequenceEqual(moi) ? [] : [.. cu.Where(x => !moi.Contains(x)).Select(x => "  thông báo cũ : " + x), .. moi.Where(x => !cu.Contains(x)).Select(x => "  thông báo mới: " + x)];
    }

    // ---------------- Dữ liệu ----------------

    private void Lam(string s) { if (s == "") return; using var c = new SqlCommand(s, _sql) { CommandTimeout = 60 }; c.ExecuteNonQuery(); }

    private void NapDuLieu(JsonElement chup)
    {
        var co = chup.GetProperty("bang").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        var so = chup.GetProperty("so").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt64());
        var doi = _bang.Keys.Where(b => !_dang.TryGetValue(b, out var cu) || cu != co.GetValueOrDefault(b, "")).ToList();
        if (doi.Count > 0)
        {
            Lam(string.Join('\n', doi.Select(b => $"ALTER TABLE [{b}] NOCHECK CONSTRAINT ALL;" + (_coTrigger.Contains(b) ? $"ALTER TABLE [{b}] DISABLE TRIGGER ALL;" : ""))));
            // Bảng khác trỏ tới bảng này cũng phải tạm bỏ kiểm tra khi xóa.
            Lam(string.Join('\n', _bang.Keys.Except(doi).Select(b => $"ALTER TABLE [{b}] NOCHECK CONSTRAINT ALL;")));
            foreach (var b in doi)
            {
                Lam($"DELETE FROM [{b}]");
                if (co.TryGetValue(b, out var ma)) Nap(b, Kho(ma));
                _dang[b] = co.GetValueOrDefault(b, "");
            }
            Lam(string.Join('\n', _bang.Keys.Select(b => $"ALTER TABLE [{b}] CHECK CONSTRAINT ALL;" + (_coTrigger.Contains(b) && doi.Contains(b) ? $"ALTER TABLE [{b}] ENABLE TRIGGER ALL;" : ""))));
        }
        // Số tự tăng tiếp theo giống bản cũ để mã dòng mới trùng nhau. Bảng chưa có dòng nào từ lúc tạo thì RESEED n cho dòng đầu là n.
        var sb = new StringBuilder();
        foreach (var b in _bang.Keys)
        {
            if (b.EndsWith("_quyen") || !_bang[b].Exists(c => c.Ten == "id")) continue;
            var n = so.GetValueOrDefault(b);
            sb.Append($"IF IDENT_CURRENT('{b}') <> {n} OR (SELECT last_value FROM sys.identity_columns WHERE object_id = OBJECT_ID('{b}')) IS NULL BEGIN IF (SELECT last_value FROM sys.identity_columns WHERE object_id = OBJECT_ID('{b}')) IS NULL DBCC CHECKIDENT('{b}', RESEED, {n + 1}) WITH NO_INFOMSGS ELSE DBCC CHECKIDENT('{b}', RESEED, {n}) WITH NO_INFOMSGS END;\n");
        }
        Lam(sb.ToString());
    }

    private void Nap(string bang, byte[] json)
    {
        var cot = _bang[bang];
        using var d = JsonDocument.Parse(json);
        var bo = new DataTable();
        foreach (var c in cot) bo.Columns.Add(new DataColumn(c.Ten, c.Kieu == typeof(DateOnly) ? typeof(DateTime) : c.Kieu == typeof(TimeOnly) ? typeof(TimeSpan) : c.Kieu) { AllowDBNull = true });
        foreach (var x in d.RootElement.EnumerateArray())
        {
            var dong = bo.NewRow();
            foreach (var c in cot) if (x.TryGetProperty(c.Ten, out var v)) dong[c.Ten] = Doi(c, v) ?? DBNull.Value;
            bo.Rows.Add(dong);
        }
        using var chep = new SqlBulkCopy(_sql, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls, null) { DestinationTableName = $"[{bang}]" };
        foreach (var c in cot) chep.ColumnMappings.Add(c.Ten, c.Ten);
        chep.WriteToServer(bo);
    }

    private static object? Doi(ChuyenDuLieu.Cot c, JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.Null) return null;
        if (ChuyenDuLieu.COT_JSON.Contains(c.Ten)) return ChuanHoaJson.Ghi(ChuanHoaJson.Doc(v.GetRawText()));
        if (c.Kieu == typeof(string)) { var s = v.ValueKind == JsonValueKind.String ? v.GetString()! : v.GetRawText(); return c.Ten.StartsWith("tim_kiem") ? TimKiem.DanhDau(s) : c.Ten == "dia_chi_ip" ? s.Split('/')[0] : s; }
        if (c.Kieu == typeof(bool)) return v.GetBoolean();
        if (c.Kieu == typeof(DateTime)) return DateTime.Parse(v.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        if (c.Kieu == typeof(DateOnly)) return DateTime.Parse(v.GetString()!, CultureInfo.InvariantCulture);
        if (c.Kieu == typeof(TimeOnly)) return TimeSpan.Parse(v.GetString()!, CultureInfo.InvariantCulture);
        if (c.Kieu == typeof(long)) return v.GetInt64();
        if (c.Kieu == typeof(int)) return v.GetInt32();
        if (c.Kieu == typeof(decimal)) return v.GetDecimal();
        if (c.Kieu == typeof(Guid)) return Guid.Parse(v.GetString()!);
        return v.GetDouble();
    }

    private Dictionary<string, (int, int)> MaKiem()
    {
        var ra = new Dictionary<string, (int, int)>();
        using var c = new SqlCommand(string.Join(" UNION ALL ", _bang.Keys.Select(b => $"SELECT '{b}', COUNT(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM [{b}]")), _sql);
        using var r = c.ExecuteReader();
        while (r.Read()) ra[r.GetString(0)] = (r.GetInt32(1), r.GetInt32(2));
        return ra;
    }

    private static readonly HashSet<string> BoCot = ["hash", "hash_truoc", "password", "last_login"];

    private List<string> SoDuLieu(JsonElement truoc, JsonElement sau, Dictionary<string, (int, int)> maTruoc)
    {
        var ra = new List<string>();
        if (sau.ValueKind == JsonValueKind.Null) { _dang.Clear(); return ra; }
        var (a, b) = (truoc.GetProperty("bang"), sau.GetProperty("bang"));
        static string M(JsonElement e, string t) => e.TryGetProperty(t, out var v) ? v.GetString()! : "";
        var maSau = MaKiem();
        foreach (var t in _bang.Keys)
        {
            var (cuDoi, moiDoi) = (M(a, t) != M(b, t), maTruoc[t] != maSau[t]);
            if (moiDoi) _dang.Remove(t);
            if (!cuDoi && !moiDoi) continue;
            var (cu, moi) = (DongCu(t, M(b, t)), DongMoi(t));
            var k = So(t, cu, moi);
            ra.AddRange(k);
        }
        return ra;
    }

    private Dictionary<string, Dictionary<string, object?>> DongCu(string t, string ma)
    {
        var ra = new Dictionary<string, Dictionary<string, object?>>();
        if (ma == "") return ra;
        using var d = JsonDocument.Parse(Kho(ma));
        foreach (var x in d.RootElement.EnumerateArray())
        {
            var dong = _bang[t].ToDictionary(c => c.Ten, c => Doi(c, x.GetProperty(c.Ten)));
            ra[Khoa(t, dong)] = dong;
        }
        return ra;
    }

    private string Khoa(string t, Dictionary<string, object?> d) =>
        _bang[t].Count <= 3 ? string.Join('/', d.Where(x => x.Key != "id").Select(x => x.Value)) : (d.TryGetValue("id", out var id) ? id : d.Values.First())?.ToString() ?? "";

    private Dictionary<string, Dictionary<string, object?>> DongMoi(string t)
    {
        var ra = new Dictionary<string, Dictionary<string, object?>>();
        using var c = new SqlCommand($"SELECT * FROM [{t}]", _sql);
        using var r = c.ExecuteReader();
        while (r.Read())
        {
            var d = new Dictionary<string, object?>();
            foreach (var k in _bang[t]) { var v = r[k.Ten]; d[k.Ten] = v is DBNull ? null : v is DateTime dt && k.Kieu == typeof(DateTime) ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : v; }
            ra[Khoa(t, d)] = d;
        }
        return ra;
    }

    private static IEnumerable<string> So(string t, Dictionary<string, Dictionary<string, object?>> cu, Dictionary<string, Dictionary<string, object?>> moi)
    {
        foreach (var k in cu.Keys.Except(moi.Keys)) yield return $"  {t}: thiếu dòng {k}: {Gon(cu[k])}";
        foreach (var k in moi.Keys.Except(cu.Keys)) yield return $"  {t}: thừa dòng {k}: {Gon(moi[k])}";
        foreach (var k in cu.Keys.Intersect(moi.Keys))
            foreach (var c in cu[k].Keys)
            {
                if (BoCot.Contains(c)) continue;
                if (cu[k][c] is Guid && moi[k][c] is Guid && c == "ma_xac_minh" || c == "ma_sua_bam" && moi[k][c] is string { Length: 64 }) continue; // mã ngẫu nhiên
                var (x, y) = (cu[k][c], moi[k][c]);
                if (Equals(x, y) || x is DateTime dx && y is DateTime dy && Math.Abs((dx - dy).TotalSeconds) < 5) continue;
                if (x is string sx && y is string sy && BoGio(BoDuoiTep(sx)) == BoGio(BoDuoiTep(sy))) continue;
                yield return $"  {t}#{k}.{c}: cũ {Ngan(x)} ≠ mới {Ngan(y)}";
            }
    }

    private static string BoMa(string s) => Regex.Replace(s, "/lap-ho-so/[A-Za-z0-9_-]{32}/", "/lap-ho-so/MA/");
    /// <summary>Tệp trùng tên được thêm đuôi ngẫu nhiên 7 ký tự.</summary>
    private static string BoDuoiTep(string s) => Regex.Replace(s, @"_[A-Za-z0-9]{7}(?=\.[a-z]{3,4}\b)", "");
    private static string BoGio(string s) => Regex.Replace(s, @"\d{4}-\d\d-\d\d[T ]\d\d:\d\d:\d\d(\.\d+)?(\+00:00|\+07:00|Z)?", "GIO");
    private static string Ngan(object? v) => v is null ? "null" : v.ToString() is { Length: > 300 } s ? s[..300] + "…" : v.ToString()!;
    private static string Gon(Dictionary<string, object?> d) => Ngan(string.Join(", ", d.Where(x => x.Value is not (null or "") && !BoCot.Contains(x.Key)).Select(x => $"{x.Key}={x.Value}")));

    // ---------------- Phiên và tệp ----------------

    /// <summary>Thông báo đang chờ của bản cũ, lưu trong cookie có ký: "&lt;base64&gt;:giờ:dấu ký", có dấu chấm đầu khi đã nén.</summary>
    private static string? GiaiThongBao(string? c)
    {
        if (string.IsNullOrEmpty(c)) return null;
        if (c.StartsWith('"')) c = Regex.Unescape(c.Trim('"'));
        c = c.Split(':')[0];
        var nen = c.StartsWith('.');
        if (nen) c = c[1..];
        if (c.StartsWith('[')) return c;
        var b = Convert.FromBase64String(c.Replace('-', '+').Replace('_', '/').PadRight((c.Length + 3) / 4 * 4, '='));
        if (!nen) return Encoding.UTF8.GetString(b);
        using var z = new System.IO.Compression.ZLibStream(new MemoryStream(b), System.IO.Compression.CompressionMode.Decompress);
        using var r = new StreamReader(z);
        return r.ReadToEnd();
    }

    private static string DoiThongBao(string json)
    {
        // [["__json_message", 0, 25, "chữ", ""], ...]
        using var m = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(m.RootElement.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Array).Select(e => new[] { e[2].GetInt32() switch { 40 => "error", 30 => "warning", 20 => "info", _ => "success" }, e[3].GetString()! }));
    }

    private string? _cho;

    private string? DatPhien(JsonElement p, DateTime luc, string? cookieThongBao)
    {
        Lam("DELETE FROM phien_dang_nhap");
        var cho = GiaiThongBao(cookieThongBao);
        _cho = cho is null ? null : DoiThongBao(cho);
        if (cho is null && p.EnumerateObject().All(x => x.Name.StartsWith("_") && x.Name != "_auth_user_id")) return null;
        var ma = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(BitConverter.GetBytes(luc.Ticks)));
        var dl = new Dictionary<string, string>();
        foreach (var x in p.EnumerateObject())
        {
            if (x.Name.StartsWith("_auth")) continue;
            if (x.Name == "_messages")
            {
                dl["thong_bao"] = DoiThongBao(x.Value.GetString()!);
            }
            else dl[x.Name] = x.Value.GetRawText();
        }
        if (cho is not null) dl["thong_bao"] = DoiThongBao(cho);
        using var c = new SqlCommand("INSERT INTO phien_dang_nhap (ma_bam, nguoi_dung_id, het_han, du_lieu) VALUES (@m, @n, @h, @d)", _sql);
        c.Parameters.AddWithValue("@m", Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(ma))));
        c.Parameters.AddWithValue("@n", p.TryGetProperty("_auth_user_id", out var u) ? long.Parse(u.ToString()) : DBNull.Value);
        c.Parameters.AddWithValue("@h", luc.AddMinutes(20));
        c.Parameters.AddWithValue("@d", JsonSerializer.Serialize(dl));
        c.ExecuteNonQuery();
        return ma;
    }

    private void NapTep(JsonElement t)
    {
        var goc = CauHinh.Chung.THU_MUC_TEP;
        if (Directory.Exists(goc)) Directory.Delete(goc, true);
        Directory.CreateDirectory(goc);
        foreach (var x in t.EnumerateObject())
        {
            var f = Path.Combine(goc, x.Name);
            Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            File.WriteAllBytes(f, Kho(x.Value.GetString()!));
        }
    }
}
