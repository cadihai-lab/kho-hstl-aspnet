using System.Data.Common;
using System.Net;
using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace KhoHstl.Tests;

/// <summary>Chỉ chạy khi có biến KHO_THU_SQL (chuỗi kết nối quyền quản trị tới SQL Server thử, không ghi tên CSDL).</summary>
public sealed class FactSqlAttribute : FactAttribute
{
    public FactSqlAttribute() { if (Environment.GetEnvironmentVariable("KHO_THU_SQL") is null) Skip = "Không có KHO_THU_SQL"; }
}

/// <summary>Trên CSDL dựng đúng như bộ cài (xếp chữ tiếng Việt), điều mà công cụ đối chiếu không thử vì nó xếp chữ theo mã.</summary>
public class CsdlThatTest
{
    private static readonly string KetNoi = Environment.GetEnvironmentVariable("KHO_THU_SQL") + ";Database=kho_unit";
    private static readonly Lazy<bool> San = new(() =>
    {
        using var db = Mo();
        db.Database.EnsureDeleted();
        CaiDatCsdl.NangCap(db);
        db.Add(new NguoiDung { Username = "quantri", HoTen = "THANH_50%", Password = "!" });
        return db.SaveChanges() > 0;
    });

    private static KhoDb Mo() => new(KhoDbFactory.CauHinhKetNoi(KetNoi).Options);
    private static KhoDb Db() { _ = San.Value; return Mo(); }

    [FactSql]
    public void Tim_mot_phan_chu_khong_bi_chu_ghep_che_mat()
    {
        using var db = Db();
        string[] co = ["THAN", "HANH", "ANH", "H", "50%", "H_5"], khong = ["X", "5%0", "HA5"];
        foreach (var s in co) Assert.True(db.NguoiDung.Any(x => x.HoTen.ToUpper().Contains(s)), s);
        foreach (var s in khong) Assert.False(db.NguoiDung.Any(x => x.HoTen.ToUpper().Contains(s)), s);
        var (q, t, h) = ("QUANT", "T", "HANH_50%");
        Assert.True(db.NguoiDung.Any(x => x.Username.ToUpper().Contains(q)));
        Assert.True(db.NguoiDung.Any(x => x.HoTen.StartsWith(t)));
        Assert.True(db.NguoiDung.Any(x => x.HoTen.EndsWith(h)));
        Assert.True(db.NguoiDung.Any(x => x.HoTen.StartsWith("T")));
    }

    [FactSql]
    public void Chu_csdl_la_tai_khoan_co_san_cua_may()
    {
        using var db = Db();
        db.Database.ExecuteSqlRaw("ALTER AUTHORIZATION ON DATABASE::kho_unit TO kho_web");
        CaiDatCsdl.NangCap(db);
        Assert.Equal(1, db.Database.SqlQueryRaw<int>("SELECT IIF(owner_sid = 0x01, 1, 0) AS Value FROM sys.databases WHERE database_id = DB_ID()").Single());
    }

    private sealed class HongLucGhi : DbTransactionInterceptor
    {
        public override InterceptionResult TransactionCommitting(DbTransaction t, TransactionEventData e, InterceptionResult r) => throw new InvalidOperationException("mất kết nối");
    }

    [FactSql]
    public async Task Hong_luc_ghi_thi_khong_bao_da_luu()
    {
        _ = San.Value;
        Environment.SetEnvironmentVariable("KhoHstl__KET_NOI", KetNoi);
        Environment.SetEnvironmentVariable("KhoHstl__THU_MUC_KHOA", Path.GetTempPath() + "khoa-unit");
        await using var app = UngDung.Tao([], b =>
        {
            b.WebHost.UseTestServer();
            b.Services.Remove(b.Services.Single(s => s.ImplementationType == typeof(DonDep)));
            b.Services.ConfigureDbContext<KhoDb>(o => o.AddInterceptors(new HongLucGhi()));
        });
        await app.StartAsync();
        var tra = await app.GetTestClient().GetAsync("/tai-khoan/dang-nhap/");
        Assert.Equal(HttpStatusCode.InternalServerError, tra.StatusCode);
        Assert.Contains("chưa được lưu", await tra.Content.ReadAsStringAsync());
    }

    [Fact]
    public void Tep_nhap_bo_do_bi_xoa_sau_mot_ngay()
    {
        var thu = Directory.CreateTempSubdirectory().FullName;
        var (cu, moi) = (Path.Combine(thu, "a.tam"), Path.Combine(thu, "b.tam"));
        File.WriteAllText(cu, ""); File.WriteAllText(moi, "");
        File.SetLastWriteTimeUtc(cu, DateTime.UtcNow.AddDays(-2));
        DonDep.DonTepTam(thu);
        Assert.False(File.Exists(cu));
        Assert.True(File.Exists(moi));
        DonDep.DonTepTam(Path.Combine(thu, "khong-co"));
        Directory.Delete(thu, true);
    }
}
