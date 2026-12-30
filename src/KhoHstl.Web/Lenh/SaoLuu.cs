using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.Lenh;

/// <summary>
/// Sao lưu và phục hồi, chạy trên máy chủ bằng quyền quản trị (tác vụ hằng ngày của Windows hoặc bấm tệp .bat).
/// Mỗi lần sao lưu tạo thư mục yyyyMMdd-HHmmss gồm csdl.zip (bản sao lưu SQL Server), tep.zip (tệp đính kèm) và SHA256SUMS.
/// Phục hồi luôn vào CSDL MỚI, không ghi đè CSDL đang dùng.
/// </summary>
public static class SaoLuu
{
    private const string BAK = "csdl.bak", CSDL = "csdl.zip", TEP = "tep.zip", BAM = "SHA256SUMS";

    private static string Ngoac(string s) => "[" + s.Replace("]", "]]") + "]";
    private static string Chuoi(string s) => "N'" + s.Replace("'", "''") + "'";
    private static string ThuMucTep => Path.GetFullPath(CauHinh.Chung.THU_MUC_TEP, LenhQuanTri.ThuMucGoc);

    /// <summary>Thư mục của máy chủ SQL ứng với thư mục trên máy này; chỉ khác nhau khi thử nghiệm với SQL Server trong máy ảo.</summary>
    private static string PhiaSql(string duong) => Environment.GetEnvironmentVariable("KHO_THU_DOI_DUONG")?.Split('|') is [var tu, var den] ? duong.Replace(tu, den) : duong;

    public static int Chay(KhoDb db)
    {
        var ch = CauHinh.Chung;
        var goc = Path.GetFullPath(ch.SAO_LUU_DIR, LenhQuanTri.ThuMucGoc);
        using var khoa = new Mutex(false, "Global\\KhoHstlSaoLuu");
        try { if (!khoa.WaitOne(TimeSpan.FromMinutes(30))) throw new LoiNghiepVu("Có lần sao lưu khác đang chạy quá 30 phút."); }
        catch (AbandonedMutexException) { } // lần trước bị tắt ngang: khóa vẫn về tay lần này
        try
        {
            var ten = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var dich = Path.Combine(goc, ten);
            if (Directory.Exists(dich)) throw new LoiNghiepVu($"Thư mục {dich} đã có. Chạy lại sau một giây.");
            Directory.CreateDirectory(dich);
            void Ghi(string s)
            {
                Console.WriteLine(s);
                File.AppendAllText(Path.Combine(goc, "sao_luu.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {s}{Environment.NewLine}");
            }
            try
            {
                Ghi($"Bắt đầu sao lưu {ten}");
                var bak = Path.Combine(dich, BAK);
                var csdl = db.Database.GetDbConnection().Database;
                using (var sql = MoMaster(db))
                {
                    Lam(sql, $"BACKUP DATABASE {Ngoac(csdl)} TO DISK = {Chuoi(PhiaSql(bak))} WITH COPY_ONLY, CHECKSUM, INIT");
                    Lam(sql, $"RESTORE VERIFYONLY FROM DISK = {Chuoi(PhiaSql(bak))} WITH CHECKSUM");
                }
                Nen(Path.Combine(dich, CSDL), [(BAK, bak)]);
                File.Delete(bak);
                if (Directory.Exists(ThuMucTep)) Nen(Path.Combine(dich, TEP), TepDinhKem.TrongThuMuc(ThuMucTep).Select(t => (t.Duong, Path.Combine(ThuMucTep, t.Duong))));
                File.WriteAllLines(Path.Combine(dich, BAM), Directory.GetFiles(dich).Where(f => Path.GetFileName(f) != BAM).Order().Select(f => $"{Bam(f)}  {Path.GetFileName(f)}"));
                Ghi($"Đã tạo {dich} ({Directory.GetFiles(dich).Sum(f => new FileInfo(f).Length) / 1048576.0:0.0} MB)");
                if (ch.SAO_LUU_DICH_2.Trim() is { Length: > 0 } hai)
                {
                    var d2 = Path.Combine(hai, ten);
                    Directory.CreateDirectory(d2);
                    foreach (var f in Directory.GetFiles(dich)) File.Copy(f, Path.Combine(d2, Path.GetFileName(f)));
                    KiemBam(d2);
                    Ghi($"Đã chép và kiểm tra bản thứ hai tại {d2}");
                }
                else Ghi("CẢNH BÁO: chưa đặt nơi sao lưu thứ hai (SAO_LUU_DICH_2 trong cau_hinh.json), mới có 1 bản trên chính máy này");
                if (ch.SAO_LUU_GIU_NGAY > 0)
                    foreach (var cu in Directory.GetDirectories(goc, "20*").Where(d => File.Exists(Path.Combine(d, BAM)) && Directory.GetLastWriteTime(d) < DateTime.Now.AddDays(-ch.SAO_LUU_GIU_NGAY)))
                    {
                        Directory.Delete(cu, true);
                        Ghi($"Đã xóa bản cũ {cu}");
                    }
                Ghi($"Hoàn tất sao lưu {ten}");
                return 0;
            }
            catch (Exception e)
            {
                Ghi($"LỖI: sao lưu {ten} thất bại: {e.Message}");
                // Có đủ SHA256SUMS nghĩa là bản thứ nhất đã trọn vẹn (chỉ hỏng ở bước sau): giữ lại. Dở dang thì xóa để không nhầm là bản tốt.
                if (!File.Exists(Path.Combine(dich, BAM))) Directory.Delete(dich, true);
                return 1;
            }
        }
        finally { khoa.ReleaseMutex(); }
    }

    /// <summary>phuc-hoi --tu &lt;thư mục sao lưu&gt; [--csdl tên]: nạp vào CSDL mới, kiểm tra nhật ký, trả tệp đính kèm còn thiếu, rồi cho chương trình dùng
    /// CSDL mới (sửa cau_hinh.json). CSDL cũ giữ nguyên.</summary>
    public static int PhucHoi(KhoDb db, Dictionary<string, string> ts)
    {
        var tu = ts.GetValueOrDefault("tu") is { Length: > 0 } t ? Path.GetFullPath(t) : throw new LoiNghiepVu("Thiếu --tu <thư mục sao lưu>.");
        if (!File.Exists(Path.Combine(tu, BAM))) throw new LoiNghiepVu($"{tu} không phải thư mục sao lưu (thiếu {BAM}).");
        KiemBam(tu);
        Console.WriteLine("Mã băm đúng.");
        var kn = new SqlConnectionStringBuilder(CauHinh.Chung.KET_NOI);
        var moi = ts.GetValueOrDefault("csdl") is { Length: > 0 } c ? c : $"KhoHSTL_{DateTime.Now:yyyyMMdd_HHmmss}";

        // Tệp .bak bung vào thư mục sao lưu của máy: tài khoản chạy SQL Server đọc được thư mục này.
        var tam = Path.Combine(Path.GetFullPath(CauHinh.Chung.SAO_LUU_DIR, LenhQuanTri.ThuMucGoc), "dang-phuc-hoi-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tam);
        try
        {
            using (var z = ZipFile.OpenRead(Path.Combine(tu, CSDL)))
            using (var vao = z.GetEntry(BAK)!.Open())
            using (var ra = File.Create(Path.Combine(tam, BAK))) vao.CopyTo(ra); // tệp mới: nhận quyền của thư mục sao lưu
            var bak = PhiaSql(Path.Combine(tam, BAK));
            using var sql = MoMaster(db);
            using (var co = new SqlCommand("SELECT DB_ID(@t)", sql) { Parameters = { new("@t", moi) } })
                if (co.ExecuteScalar() is not DBNull) throw new LoiNghiepVu($"CSDL {moi} đã có. Dừng để không ghi đè.");
            var thuMuc = (string)new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400))", sql).ExecuteScalar();
            var chuyen = new List<string>();
            using (var r = new SqlCommand($"RESTORE FILELISTONLY FROM DISK = {Chuoi(bak)}", sql).ExecuteReader())
                while (r.Read()) chuyen.Add($"MOVE {Chuoi(r.GetString(0))} TO {Chuoi(thuMuc + moi + (r.GetString(2) == "L" ? "_log.ldf" : $"_{chuyen.Count}.mdf"))}");
            Lam(sql, $"RESTORE DATABASE {Ngoac(moi)} FROM DISK = {Chuoi(bak)} WITH CHECKSUM, {string.Join(", ", chuyen)}");
        }
        finally { Directory.Delete(tam, true); }

        kn.InitialCatalog = moi;
        using var dbMoi = LenhQuanTri.MoDb(kn.ConnectionString);
        CaiDatCsdl.NangCap(dbMoi); // bản sao lưu của phiên bản trước thì nâng cấp theo chương trình đang cài
        var (hopLe, n, loi) = NhatKy.KiemTraChuoi(dbMoi);
        if (!hopLe) throw new LoiNghiepVu($"Nhật ký trong bản sao lưu không toàn vẹn ({loi.Count} lỗi): {loi[0]} CSDL vừa nạp ({moi}) để nguyên cho xem, chương trình vẫn dùng CSDL cũ.");
        Console.WriteLine($"Đã nạp vào CSDL mới {moi}: {dbMoi.HoSo.Count():N0} hồ sơ, nhật ký toàn vẹn {n:N0} dòng.");
        if (File.Exists(Path.Combine(tu, TEP)))
        {
            using var z = ZipFile.OpenRead(Path.Combine(tu, TEP));
            TepDinhKem.Chep(z.Entries.Where(e => e.Name != "").Select(e => (e.FullName, e.Length, (Func<Stream>)e.Open)));
        }
        DoiCsdl(kn.ConnectionString);
        Console.WriteLine($"Chương trình đã chuyển sang {moi}. CSDL cũ ({db.Database.GetDbConnection().Database}) giữ nguyên.");
        return 0;
    }

    private static void DoiCsdl(string ketNoi)
    {
        var tep = Path.Combine(LenhQuanTri.ThuMucGoc, "cau_hinh.json");
        if (!File.Exists(tep)) { Console.WriteLine("Không có cau_hinh.json: tự đổi chuỗi kết nối."); return; }
        var j = JsonNode.Parse(File.ReadAllText(tep))!;
        j["KhoHstl"]!["KET_NOI"] = ketNoi;
        File.WriteAllText(tep, j.ToJsonString(new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    private static SqlConnection MoMaster(KhoDb db)
    {
        var sql = new SqlConnection(new SqlConnectionStringBuilder(db.Database.GetConnectionString()) { InitialCatalog = "master" }.ConnectionString);
        sql.Open();
        return sql;
    }

    private static void Lam(SqlConnection sql, string s) { using var c = new SqlCommand(s, sql) { CommandTimeout = 7200 }; c.ExecuteNonQuery(); }

    private static void Nen(string zip, IEnumerable<(string Ten, string Tep)> ds)
    {
        using var z = ZipFile.Open(zip, ZipArchiveMode.Create);
        foreach (var (ten, tep) in ds) z.CreateEntryFromFile(tep, ten, CompressionLevel.Fastest);
    }

    private static string Bam(string tep) { using var f = File.OpenRead(tep); return Convert.ToHexStringLower(SHA256.HashData(f)); }

    private static void KiemBam(string thuMuc)
    {
        foreach (var p in File.ReadAllLines(Path.Combine(thuMuc, BAM)).Select(d => d.Split("  ", 2)).Where(p => p.Length == 2))
            if (!File.Exists(Path.Combine(thuMuc, p[1])) || Bam(Path.Combine(thuMuc, p[1])) != p[0]) throw new LoiNghiepVu($"Sai mã băm: {Path.Combine(thuMuc, p[1])}. Bản sao lưu này hỏng, dùng bản khác.");
    }
}
