using System.Data;
using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace KhoHstl.Lenh;

/// <summary>
/// Chuyển toàn bộ dữ liệu từ bản cũ (PostgreSQL) sang SQL Server: giữ nguyên mã số từng dòng, nhật ký và chuỗi băm.
/// Mọi tài khoản nhận mật khẩu tạm mặc định và phải đổi khi đăng nhập (chi nhánh yêu cầu 30/12/2026); --giu-mat-khau thì giữ mật khẩu cũ.
/// Chỉ đọc ở nguồn. Ở đích chạy trọn trong một giao dịch: có sai lệch nào thì bỏ hết, CSDL đích như trước khi chạy.
/// </summary>
public static class ChuyenDuLieu
{
    private static readonly HashSet<string> KHONG_CHUYEN = ["phien_dang_nhap", "thuc_hanh_thuchanhphien"];
    internal static readonly HashSet<string> COT_JSON = ["du_lieu_truoc", "du_lieu_sau", "so_do", "nguoi_da_sua"];

    public static int Chay(KhoDb db, Dictionary<string, string> ts)
    {
        var nguon = ts.GetValueOrDefault("nguon") ?? (ts.TryGetValue("env", out var e) ? TuTepEnv(e) : throw new LoiNghiepVu("Thiếu --nguon \"Host=...;Database=...;Username=...;Password=...\" hoặc --env <tệp .env của bản cũ>"));
        using var pg = new NpgsqlConnection(nguon + ";Command Timeout=3600");
        pg.Open();
        using var gdNguon = pg.BeginTransaction(IsolationLevel.RepeatableRead); // mọi bảng đọc ở cùng một thời điểm
        ChayLenh(pg, gdNguon, "SET TRANSACTION READ ONLY");

        CaiDatCsdl.NangCap(db);
        if (db.HoSo.Any() && !ts.ContainsKey("ghi-de")) throw new LoiNghiepVu("CSDL đích đã có hồ sơ. Thêm --ghi-de nếu muốn thay toàn bộ bằng dữ liệu của bản cũ.");

        var bang = CacBang(db);
        KiemTraNguon(pg, gdNguon, bang);

        var sql = (SqlConnection)db.Database.GetDbConnection();
        if (sql.State != ConnectionState.Open) sql.Open();
        using var gd = sql.BeginTransaction();
        void Lam(string s) { using var c = new SqlCommand(s, sql, gd) { CommandTimeout = 3600 }; c.ExecuteNonQuery(); }
        foreach (var b in bang.Keys) Lam($"ALTER TABLE [dbo].[{b}] NOCHECK CONSTRAINT ALL; IF EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id = OBJECT_ID('dbo.{b}')) ALTER TABLE [dbo].[{b}] DISABLE TRIGGER ALL");
        foreach (var b in bang.Keys) Lam($"DELETE FROM [dbo].[{b}]");
        Lam("DELETE FROM [dbo].[phien_dang_nhap]");

        long tong = 0;
        foreach (var (b, cot) in bang)
        {
            using var doc = new NpgsqlCommand($"SELECT {string.Join(',', cot.Select(c => c.Kieu == typeof(string) ? $"\"{c.Ten}\"::text" : $"\"{c.Ten}\""))} FROM public.\"{b}\" ORDER BY 1", pg, gdNguon).ExecuteReader();
            using var chep = new SqlBulkCopy(sql, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls, gd) { DestinationTableName = $"[dbo].[{b}]", BulkCopyTimeout = 3600, BatchSize = 5000 };
            foreach (var c in cot) chep.ColumnMappings.Add(c.Ten, c.Ten);
            var bo = new DataTable();
            foreach (var c in cot) bo.Columns.Add(new DataColumn(c.Ten, c.Kieu == typeof(DateOnly) ? typeof(DateTime) : c.Kieu == typeof(TimeOnly) ? typeof(TimeSpan) : c.Kieu) { AllowDBNull = true });
            long n = 0;
            while (doc.Read())
            {
                var dong = bo.NewRow();
                for (var i = 0; i < cot.Count; i++) dong[i] = Doi(cot[i], doc.IsDBNull(i) ? null : doc.GetValue(i));
                bo.Rows.Add(dong);
                n++;
                if (bo.Rows.Count >= 5000) { chep.WriteToServer(bo); bo.Clear(); }
            }
            if (bo.Rows.Count > 0) chep.WriteToServer(bo);
            using var dem = new SqlCommand($"SELECT COUNT_BIG(*) FROM [dbo].[{b}]", sql, gd);
            var co = (long)dem.ExecuteScalar()!;
            if (co != n) throw new LoiNghiepVu($"Bảng {b}: nguồn {n} dòng, đích {co} dòng.");
            if (n > 0) Console.WriteLine($"  {b,-34} {n,10:N0} dòng");
            tong += n;
        }
        foreach (var b in bang.Keys)
        {
            Lam($"ALTER TABLE [dbo].[{b}] WITH CHECK CHECK CONSTRAINT ALL; IF EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id = OBJECT_ID('dbo.{b}')) ALTER TABLE [dbo].[{b}] ENABLE TRIGGER ALL");
            Lam($"IF OBJECTPROPERTY(OBJECT_ID('dbo.{b}'), 'TableHasIdentity') = 1 AND EXISTS (SELECT 1 FROM [dbo].[{b}]) DBCC CHECKIDENT('dbo.{b}', RESEED) WITH NO_INFOMSGS");
        }

        db.Database.UseTransaction(gd);
        var datTam = CauHinh.Chung.MAT_KHAU_TAM != "" && !ts.ContainsKey("giu-mat-khau");
        if (datTam) DatMatKhauTam(db);
        var (hopLe, soDong, loi) = NhatKy.KiemTraChuoi(db);
        db.Database.UseTransaction(null);
        if (!hopLe) throw new LoiNghiepVu($"Nhật ký sau khi chuyển không khớp mã băm ({loi.Count} lỗi). Dòng đầu: {loi[0]}");
        gd.Commit();
        Console.WriteLine($"Đã chuyển {tong:N0} dòng của {bang.Count} bảng. Nhật ký toàn vẹn: {soDong:N0} dòng.");

        if (datTam) Console.WriteLine($"Mật khẩu tạm của mọi tài khoản: {CauHinh.Chung.MAT_KHAU_TAM} (phải đổi khi đăng nhập lần đầu).");

        if (ts.TryGetValue("tep-nguon", out var tep)) ChepTep(tep);
        return 0;
    }

    /// <summary>Đặt mật khẩu tạm và cờ phải đổi cho mọi tài khoản, ghi một dòng nhật ký.</summary>
    private static void DatMatKhauTam(KhoDb db)
    {
        foreach (var id in db.NguoiDung.Select(x => x.Id).ToList())
        {
            var bam = MatKhau.TaoBam(CauHinh.Chung.MAT_KHAU_TAM);
            db.NguoiDung.Where(x => x.Id == id).ExecuteUpdate(s => s.SetProperty(x => x.Password, bam).SetProperty(x => x.BatBuocDoiMatKhau, true)
                .SetProperty(x => x.SoLanDangNhapSai, 0).SetProperty(x => x.KhoaDen, (DateTime?)null));
        }
        db.Ghi(NhatKyHeThong.CacHanhDong.DAT_LAI_MAT_KHAU, moTa: "Chuyển dữ liệu từ bản cũ: đặt mật khẩu tạm cho mọi tài khoản, phải đổi khi đăng nhập");
    }

    internal sealed record Cot(string Ten, Type Kieu);

    internal static SortedDictionary<string, List<Cot>> CacBang(KhoDb db)
    {
        var ra = new SortedDictionary<string, List<Cot>>(StringComparer.Ordinal);
        foreach (var t in db.Model.GetRelationalModel().Tables)
            if (!KHONG_CHUYEN.Contains(t.Name) && t.Name != "nhat_ky_chan_truncate")
                ra[t.Name] = [.. t.Columns.OrderBy(c => c.Name == "id" ? 0 : 1).Select(c => new Cot(c.Name, Nullable.GetUnderlyingType(c.PropertyMappings[0].Property.ClrType) ?? c.PropertyMappings[0].Property.ClrType))];
        return ra;
    }

    private static object Doi(Cot c, object? v)
    {
        if (v is null) return DBNull.Value;
        if (COT_JSON.Contains(c.Ten)) return ChuanHoaJson.Ghi(ChuanHoaJson.Doc((string)v));
        if (c.Ten == "dia_chi_ip" && v is string ip) return ip.Split('/')[0];
        if (c.Ten.StartsWith("tim_kiem")) return TimKiem.DanhDau((string)v);
        return v switch
        {
            DateOnly d => d.ToDateTime(TimeOnly.MinValue),
            TimeOnly t => t.ToTimeSpan(),
            short or int or long when c.Kieu == typeof(long) => Convert.ToInt64(v),
            short or int or long when c.Kieu == typeof(int) => Convert.ToInt32(v),
            _ => v,
        };
    }

    private static void KiemTraNguon(NpgsqlConnection pg, NpgsqlTransaction gd, SortedDictionary<string, List<Cot>> bang)
    {
        var co = new Dictionary<string, HashSet<string>>();
        using (var r = new NpgsqlCommand("SELECT table_name, column_name FROM information_schema.columns WHERE table_schema = 'public'", pg, gd).ExecuteReader())
            while (r.Read()) (co.TryGetValue(r.GetString(0), out var s) ? s : co[r.GetString(0)] = []).Add(r.GetString(1));
        var thieu = bang.SelectMany(b => b.Value.Where(c => !co.TryGetValue(b.Key, out var s) || !s.Contains(c.Ten)).Select(c => $"{b.Key}.{c.Ten}")).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu($"Bản cũ chưa phải bản mới nhất, thiếu cột: {string.Join(", ", thieu)}. Cập nhật bản cũ trước rồi chạy lại.");
        var la = bang.SelectMany(b => co[b.Key].Where(c => b.Value.All(x => x.Ten != c)).Select(c => $"{b.Key}.{c}"))
            .Concat(co.Keys.Where(t => !bang.ContainsKey(t) && !t.StartsWith("django_") && !t.StartsWith("auth_") && !KHONG_CHUYEN.Contains(t) && !t.StartsWith("tai_khoan_nguoidung_"))).ToList();
        if (la.Count > 0) throw new LoiNghiepVu($"Bản cũ có dữ liệu mà bản mới chưa biết: {string.Join(", ", la)}. Cần cập nhật bản mới trước.");
    }

    private static void ChayLenh(NpgsqlConnection pg, NpgsqlTransaction gd, string s) { using var c = new NpgsqlCommand(s, pg, gd); c.ExecuteNonQuery(); }

    private static string TuTepEnv(string tep)
    {
        var d = File.ReadAllLines(tep).Select(l => l.Split('=', 2)).Where(p => p.Length == 2 && !p[0].TrimStart().StartsWith('#')).ToDictionary(p => p[0].Trim(), p => p[1].Trim().Trim('"', '\''));
        return new NpgsqlConnectionStringBuilder
        {
            Host = d.GetValueOrDefault("DB_HOST", "localhost"), Port = int.Parse(d.GetValueOrDefault("DB_PORT", "5432")),
            Database = d.GetValueOrDefault("DB_NAME", "kho_hstl"), Username = d.GetValueOrDefault("DB_USER", "kho_hstl_app"), Password = d.GetValueOrDefault("DB_PASSWORD", ""),
        }.ConnectionString;
    }

    /// <summary>Chép tệp đính kèm, giữ nguyên thư mục con; tệp đã có đúng dung lượng thì bỏ qua.</summary>
    private static void ChepTep(string nguon)
    {
        var dich = Path.GetFullPath(CauHinh.Chung.THU_MUC_TEP, LenhQuanTri.ThuMucGoc);
        int n = 0, bo = 0;
        foreach (var f in Directory.EnumerateFiles(nguon, "*", SearchOption.AllDirectories))
        {
            var t = Path.Combine(dich, Path.GetRelativePath(nguon, f));
            if (File.Exists(t) && new FileInfo(t).Length == new FileInfo(f).Length) { bo++; continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(t)!);
            File.Copy(f, t, true);
            n++;
        }
        Console.WriteLine($"Đã chép {n} tệp đính kèm{(bo > 0 ? $", {bo} tệp đã có sẵn" : "")}.");
    }
}
