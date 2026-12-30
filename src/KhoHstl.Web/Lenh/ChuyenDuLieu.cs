using System.Data;
using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace KhoHstl.Lenh;

/// <summary>
/// Chuyển toàn bộ dữ liệu từ bản cũ (PostgreSQL) sang SQL Server: giữ nguyên mã số từng dòng, nhật ký và chuỗi băm.
/// Mọi tài khoản nhận mật khẩu tạm mặc định và phải đổi khi đăng nhập (chi nhánh yêu cầu 30/12/2026); --giu-mat-khau thì giữ mật khẩu cũ.
/// Nguồn là CSDL của bản cũ (--env, --nguon) hoặc gói do lệnh xuat-du-lieu-cu tạo ra trên máy cũ (--goi). Chỉ đọc ở nguồn. Ở đích chạy trọn trong một giao dịch: có sai lệch nào thì bỏ hết, CSDL đích như trước khi chạy.
/// </summary>
public static class ChuyenDuLieu
{
    internal static readonly HashSet<string> KHONG_CHUYEN = ["phien_dang_nhap", "thuc_hanh_thuchanhphien"];
    internal static readonly HashSet<string> COT_JSON = ["du_lieu_truoc", "du_lieu_sau", "so_do", "nguoi_da_sua"];

    public static int Chay(KhoDb db, Dictionary<string, string> ts)
    {
        var bang = CacBang(db);
        using INguon nguon = ts.TryGetValue("goi", out var goi) ? new NguonGoi(goi) : new NguonPostgres(ts);
        nguon.KiemTra(bang);

        CaiDatCsdl.NangCap(db);
        if (db.HoSo.Any() && !ts.ContainsKey("ghi-de")) throw new LoiNghiepVu("CSDL đích đã có hồ sơ. Thêm --ghi-de nếu muốn thay toàn bộ bằng dữ liệu của bản cũ.");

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
            using var chep = new SqlBulkCopy(sql, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls, gd) { DestinationTableName = $"[dbo].[{b}]", BulkCopyTimeout = 3600, BatchSize = 5000 };
            foreach (var c in cot) chep.ColumnMappings.Add(c.Ten, c.Ten);
            var bo = new DataTable();
            foreach (var c in cot) bo.Columns.Add(new DataColumn(c.Ten, c.Kieu == typeof(DateOnly) ? typeof(DateTime) : c.Kieu == typeof(TimeOnly) ? typeof(TimeSpan) : c.Kieu) { AllowDBNull = true });
            long n = 0;
            foreach (var gt in nguon.Doc(b, cot))
            {
                var dong = bo.NewRow();
                for (var i = 0; i < cot.Count; i++) dong[i] = Doi(cot[i], gt[i]);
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
        // Nhật ký của chính bản cũ đã có chỗ sai từ trước thì chuyển sang cũng sai y như vậy: người chạy lệnh phải xem và nói rõ là chấp nhận.
        if (!hopLe && !ts.ContainsKey("chap-nhan-nhat-ky-loi"))
            throw new LoiNghiepVu($"Nhật ký sau khi chuyển không khớp mã băm ({loi.Count} lỗi). Dòng đầu: {loi[0]} Chạy lệnh kiem_tra_nhat_ky ở bản cũ: nếu bản cũ cũng báo đúng các dòng này thì lỗi có sẵn từ trước, chạy lại với --chap-nhan-nhat-ky-loi.");
        gd.Commit();
        Console.WriteLine($"Đã chuyển {tong:N0} dòng của {bang.Count} bảng. {(hopLe ? "Nhật ký toàn vẹn" : $"NHẬT KÝ CÓ {loi.Count} LỖI SẴN CÓ")}: {soDong:N0} dòng.");

        if (datTam) Console.WriteLine($"Mật khẩu tạm của mọi tài khoản: {CauHinh.Chung.MAT_KHAU_TAM} (phải đổi khi đăng nhập lần đầu).");

        nguon.ChepTep(ts.GetValueOrDefault("tep-nguon"));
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
}
