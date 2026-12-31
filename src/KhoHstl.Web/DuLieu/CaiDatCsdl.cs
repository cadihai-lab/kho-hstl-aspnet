using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.DuLieu;

/// <summary>Tạo hoặc nâng cấp cấu trúc CSDL. Bộ cài gọi bằng tài khoản quản trị; tài khoản chạy web không có quyền này.</summary>
public static partial class CaiDatCsdl
{
    public static void NangCap(KhoDb db)
    {
        db.Database.Migrate();
        // Người đọc không chờ người ghi (như PostgreSQL).
        db.Database.ExecuteSqlRaw("""
            IF (SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID()) = 0
                EXEC('ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE')
            -- Bản Express mặc định đóng CSDL khi không còn ai nối vào, lần mở lại rất chậm.
            IF (SELECT is_auto_close_on FROM sys.databases WHERE database_id = DB_ID()) = 1 ALTER DATABASE CURRENT SET AUTO_CLOSE OFF
            -- Chủ CSDL là người đã cài thì khi tài khoản ấy bị xóa, hoặc CSDL phục hồi sang máy khác, các thủ tục chạy bằng quyền chủ (thực hành) hỏng.
            DECLARE @chu nvarchar(300) = N'ALTER AUTHORIZATION ON DATABASE::' + QUOTENAME(DB_NAME()) + N' TO ' + QUOTENAME(SUSER_SNAME(0x01));
            IF (SELECT owner_sid FROM sys.databases WHERE database_id = DB_ID()) <> 0x01 EXEC(@chu);
            """);
        foreach (var khoi in Go().Split(DocTep("BaoVe.sql") + "\nGO\n" + DocTep("ThucHanh.sql")))
            if (!string.IsNullOrWhiteSpace(khoi)) db.Database.ExecuteSqlRaw(khoi.Replace("{", "{{").Replace("}", "}}"));
        DuLieuGoc(db);
    }

    /// <summary>Tài khoản chạy web chỉ được đọc, ghi dữ liệu và gọi thủ tục có sẵn; không sửa cấu trúc, không sửa hay xóa nhật ký. Tên đăng nhập SQL đã có thì
    /// dùng luôn (thử nghiệm), chưa có thì tạo từ tài khoản Windows. Chạy lại nhiều lần không sao.</summary>
    public static void CapQuyen(KhoDb db, string taiKhoan)
    {
        var (t, c) = ("[" + taiKhoan.Replace("]", "]]") + "]", "N'" + taiKhoan.Replace("'", "''") + "'");
#pragma warning disable EF1002 // tên tài khoản đã được đặt trong ngoặc, thoát ký tự ở trên
        db.Database.ExecuteSqlRaw($$"""
            IF SUSER_ID({{c}}) IS NULL CREATE LOGIN {{t}} FROM WINDOWS WITH DEFAULT_DATABASE = [master];
            -- CSDL phục hồi từ máy khác mang theo người dùng cũ không còn khớp với tài khoản của máy này.
            IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = {{c}} AND sid <> SUSER_SID({{c}})) DROP USER {{t}};
            IF USER_ID({{c}}) IS NULL CREATE USER {{t}} FOR LOGIN {{t}};
            ALTER ROLE db_datareader ADD MEMBER {{t}};
            ALTER ROLE db_datawriter ADD MEMBER {{t}};
            GRANT EXECUTE ON SCHEMA::dbo TO {{t}};
            DENY UPDATE, DELETE ON dbo.nhat_ky_nhatkyhethong TO {{t}};
            """);
#pragma warning restore EF1002
    }

    /// <summary>Danh sách quyền và vai trò ban đầu, chỉ nạp khi bảng còn trống.</summary>
    public static void DuLieuGoc(KhoDb db)
    {
        if (db.Quyen.Any() || db.VaiTro.Any()) return;
        using var d = JsonDocument.Parse(DocTep("du_lieu_goc.json"));
        var quyen = d.RootElement.GetProperty("quyen").EnumerateArray()
            .Select(q => new Quyen { Ma = q[0].GetString()!, Ten = q[1].GetString()!, Nhom = q[2].GetString()! }).ToList();
        foreach (var q in quyen) { db.Add(q); db.SaveChanges(); } // từng dòng để id theo đúng thứ tự
        var theoMa = quyen.ToDictionary(q => q.Ma);
        foreach (var v in d.RootElement.GetProperty("vai_tro").EnumerateArray())
        {
            db.Add(new VaiTro
            {
                Ma = v.GetProperty("ma").GetString()!, Ten = v.GetProperty("ten").GetString()!,
                MoTa = v.GetProperty("mo_ta").GetString()!, Nguon = v.GetProperty("nguon").GetString()!,
                DsQuyen = [.. v.GetProperty("quyen").EnumerateArray().Select(q => theoMa[q.GetString()!])],
            });
            db.SaveChanges();
        }
    }

    private static string DocTep(string ten)
    {
        using var r = new StreamReader(typeof(CaiDatCsdl).Assembly.GetManifestResourceStream("KhoHstl." + ten)!);
        return r.ReadToEnd();
    }

    [GeneratedRegex(@"^GO\s*$", RegexOptions.Multiline)]
    private static partial Regex Go();
}
