using System.Data;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using KhoHstl.DuLieu;
using Npgsql;
using static KhoHstl.Lenh.ChuyenDuLieu;

namespace KhoHstl.Lenh;

/// <summary>Nơi lấy dữ liệu của bản cũ.</summary>
internal interface INguon : IDisposable
{
    /// <summary>Bản cũ phải có đúng các bảng, cột mà bản mới biết; thiếu hay thừa đều dừng để không mất dữ liệu.</summary>
    void KiemTra(SortedDictionary<string, List<Cot>> bang);
    IEnumerable<object?[]> Doc(string bang, List<Cot> cot);
    /// <summary>Chép tệp đính kèm sang thư mục tệp của bản mới, giữ nguyên thư mục con; tệp đã có đúng dung lượng thì bỏ qua.</summary>
    void ChepTep(string? thuMuc);
}

internal sealed class NguonPostgres : INguon
{
    private readonly NpgsqlConnection _pg;
    private readonly NpgsqlTransaction _gd;

    public NguonPostgres(Dictionary<string, string> ts)
    {
        var nguon = ts.GetValueOrDefault("nguon") ?? (ts.TryGetValue("env", out var e) ? TuTepEnv(e)
            : throw new LoiNghiepVu("Thiếu nguồn: --goi <tệp .zip lấy từ máy cũ>, --env <tệp .env của bản cũ> hoặc --nguon \"Host=...;Database=...;Username=...;Password=...\"."));
        _pg = new(nguon + ";Command Timeout=3600");
        _pg.Open();
        _gd = _pg.BeginTransaction(IsolationLevel.RepeatableRead); // mọi bảng đọc ở cùng một thời điểm
        using var c = new NpgsqlCommand("SET TRANSACTION READ ONLY", _pg, _gd);
        c.ExecuteNonQuery();
    }

    public void KiemTra(SortedDictionary<string, List<Cot>> bang)
    {
        var co = new Dictionary<string, HashSet<string>>();
        using (var r = new NpgsqlCommand("SELECT table_name, column_name FROM information_schema.columns WHERE table_schema = 'public'", _pg, _gd).ExecuteReader())
            while (r.Read()) (co.TryGetValue(r.GetString(0), out var s) ? s : co[r.GetString(0)] = []).Add(r.GetString(1));
        var thieu = bang.SelectMany(b => b.Value.Where(c => !co.TryGetValue(b.Key, out var s) || !s.Contains(c.Ten)).Select(c => $"{b.Key}.{c.Ten}")).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu($"Bản cũ chưa phải bản mới nhất, thiếu cột: {string.Join(", ", thieu)}. Cập nhật bản cũ trước rồi chạy lại.");
        // Bảng nối nhiều-nhiều của bản cũ có thêm cột id riêng; bản mới dùng khóa ghép nên không cần.
        var la = bang.SelectMany(b => co[b.Key].Where(c => c != "id" && b.Value.All(x => x.Ten != c)).Select(c => $"{b.Key}.{c}"))
            .Concat(co.Keys.Where(t => !bang.ContainsKey(t) && !t.StartsWith("django_") && !t.StartsWith("auth_") && !KHONG_CHUYEN.Contains(t) && !t.StartsWith("tai_khoan_nguoidung_"))).ToList();
        if (la.Count > 0) throw new LoiNghiepVu($"Bản cũ có dữ liệu mà bản mới chưa biết: {string.Join(", ", la)}. Cần cập nhật bản mới trước.");
    }

    public IEnumerable<object?[]> Doc(string bang, List<Cot> cot)
    {
        using var doc = new NpgsqlCommand($"SELECT {string.Join(',', cot.Select(c => c.Kieu == typeof(string) ? $"\"{c.Ten}\"::text" : $"\"{c.Ten}\""))} FROM public.\"{bang}\" ORDER BY 1", _pg, _gd).ExecuteReader();
        while (doc.Read())
        {
            var dong = new object?[cot.Count];
            for (var i = 0; i < cot.Count; i++) dong[i] = doc.IsDBNull(i) ? null : doc.GetValue(i);
            yield return dong;
        }
    }

    public void ChepTep(string? thuMuc)
    {
        if (thuMuc is null) return;
        TepDinhKem.Chep(TepDinhKem.TrongThuMuc(thuMuc));
    }

    private static string TuTepEnv(string tep)
    {
        var d = File.ReadAllLines(tep).Select(l => l.Split('=', 2)).Where(p => p.Length == 2 && !p[0].TrimStart().StartsWith('#')).ToDictionary(p => p[0].Trim(), p => p[1].Trim().Trim('"', '\''));
        return new NpgsqlConnectionStringBuilder
        {
            Host = d.GetValueOrDefault("DB_HOST", "localhost"), Port = int.Parse(d.GetValueOrDefault("DB_PORT", "5432")),
            Database = d.GetValueOrDefault("DB_NAME", "kho_hstl"), Username = d.GetValueOrDefault("DB_USER", "kho_hstl_app"), Password = d.GetValueOrDefault("DB_PASSWORD", ""),
        }.ConnectionString;
    }

    public void Dispose() { _gd.Dispose(); _pg.Dispose(); }
}

/// <summary>Gói .zip lấy từ máy cũ: bang/&lt;tên bảng&gt;.jsonl (dòng đầu là tên cột, mỗi dòng sau là một mảng giá trị) và tep/... (tệp đính kèm).</summary>
internal sealed class NguonGoi(string tep) : INguon
{
    private readonly ZipArchive _zip = File.Exists(tep) ? ZipFile.OpenRead(tep) : throw new LoiNghiepVu($"Không thấy gói dữ liệu {tep}.");

    private static string Ten(string bang) => $"bang/{bang}.jsonl";

    /// <summary>Lệnh xuat-du-lieu-cu: chạy trên máy đang có bản cũ, chỉ đọc.</summary>
    public static int Xuat(KhoDb db, Dictionary<string, string> ts)
    {
        var ra = ts.GetValueOrDefault("ra") is { Length: > 0 } x ? x : throw new LoiNghiepVu("Thiếu --ra <tệp .zip sẽ tạo>.");
        if (File.Exists(ra)) throw new LoiNghiepVu($"Tệp {ra} đã có, không ghi đè.");
        var bang = CacBang(db);
        using var nguon = new NguonPostgres(ts);
        nguon.KiemTra(bang);
        var tam = ra + ".dang-ghi";
        long tong = 0, soTep = 0;
        using (var zip = new ZipArchive(File.Create(tam), ZipArchiveMode.Create))
        {
            foreach (var (b, cot) in bang)
            {
                using var w = new StreamWriter(zip.CreateEntry(Ten(b), CompressionLevel.Fastest).Open(), new UTF8Encoding(false));
                w.WriteLine(JsonSerializer.Serialize(cot.Select(c => c.Ten)));
                foreach (var dong in nguon.Doc(b, cot)) { w.WriteLine(JsonSerializer.Serialize(dong)); tong++; }
                w.WriteLine("\"het\"");
            }
            if (ts.GetValueOrDefault("tep-nguon") is { Length: > 0 } tm && Directory.Exists(tm))
                foreach (var (duong, _, mo) in TepDinhKem.TrongThuMuc(tm))
                {
                    using var vao = mo();
                    using var o = zip.CreateEntry("tep/" + duong, CompressionLevel.Fastest).Open();
                    vao.CopyTo(o);
                    soTep++;
                }
        }
        File.Move(tam, ra);
        Console.WriteLine($"Đã lấy {tong:N0} dòng của {bang.Count} bảng và {soTep:N0} tệp đính kèm vào {ra}.");
        return 0;
    }

    public void KiemTra(SortedDictionary<string, List<Cot>> bang)
    {
        foreach (var (b, cot) in bang)
        {
            using var r = new StreamReader((_zip.GetEntry(Ten(b)) ?? throw new LoiNghiepVu($"Gói dữ liệu thiếu bảng {b}.")).Open());
            var co = JsonSerializer.Deserialize<string[]>(r.ReadLine() ?? "[]")!;
            if (!co.SequenceEqual(cot.Select(c => c.Ten))) throw new LoiNghiepVu($"Gói dữ liệu làm bằng phiên bản khác (bảng {b} khác cột). Lấy lại gói bằng đúng bộ cài này.");
        }
    }

    public IEnumerable<object?[]> Doc(string bang, List<Cot> cot)
    {
        using var r = new StreamReader(_zip.GetEntry(Ten(bang))!.Open());
        r.ReadLine();
        while (r.ReadLine() is { } dong)
        {
            if (dong == "\"het\"") yield break;
            using var j = JsonDocument.Parse(dong);
            yield return [.. j.RootElement.EnumerateArray().Select((v, i) => v.ValueKind == JsonValueKind.Null ? null : v.Deserialize(cot[i].Kieu))];
        }
        throw new LoiNghiepVu($"Gói dữ liệu bị cụt ở bảng {bang}. Chép lại tệp từ máy cũ.");
    }

    public void ChepTep(string? thuMuc) => TepDinhKem.Chep(_zip.Entries.Where(e => e.FullName.StartsWith("tep/") && e.Name != "").Select(e => (e.FullName[4..], e.Length, (Func<Stream>)e.Open)));

    public void Dispose() => _zip.Dispose();
}

internal static class TepDinhKem
{
    public static IEnumerable<(string Duong, long Dai, Func<Stream> Mo)> TrongThuMuc(string goc) =>
        Directory.EnumerateFiles(goc, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(goc, f).Replace('\\', '/'), new FileInfo(f).Length, (Func<Stream>)(() => File.OpenRead(f))));

    public static void Chep(IEnumerable<(string Duong, long Dai, Func<Stream> Mo)> ds)
    {
        var dich = Path.GetFullPath(CauHinh.Chung.THU_MUC_TEP, LenhQuanTri.ThuMucGoc);
        int n = 0, bo = 0;
        foreach (var (duong, dai, mo) in ds)
        {
            var t = Path.GetFullPath(duong, dich);
            if (!t.StartsWith(dich + Path.DirectorySeparatorChar)) throw new LoiNghiepVu($"Tên tệp không hợp lệ trong gói: {duong}");
            if (File.Exists(t) && new FileInfo(t).Length == dai) { bo++; continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(t)!);
            using var vao = mo();
            using var ra = File.Create(t);
            vao.CopyTo(ra);
            n++;
        }
        Console.WriteLine($"Đã chép {n} tệp đính kèm{(bo > 0 ? $", {bo} tệp đã có sẵn" : "")}.");
    }
}
