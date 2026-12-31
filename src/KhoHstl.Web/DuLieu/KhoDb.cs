using System.Data;
using System.Reflection;
using KhoHstl.NghiepVu;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KhoHstl.DuLieu;

/// <summary>Cơ sở dữ liệu của hệ thống. Tên bảng, tên cột trùng với bản cũ để chuyển dữ liệu được nguyên vẹn.</summary>
public partial class KhoDb(DbContextOptions<KhoDb> o, NguCanh? nguCanh = null) : DbContext(o)
{
    /// <summary>Người đang thao tác, để nhật ký tự ghi nhận. Trống khi chạy bằng lệnh.</summary>
    public NguCanh NguCanh { get; } = nguCanh ?? new NguCanh();
    public NenTang.CauHinh CauHinhChung => NenTang.CauHinh.Chung;

    public DbSet<PhienDangNhap> PhienDangNhap => Set<PhienDangNhap>();

    /// <summary>Các bảng có trigger ở CSDL (xem Migrations/BaoVe.sql).</summary>
    public static readonly string[] BangCoTrigger =
    [
        "nhat_ky_nhatkyhethong", "ho_so_hoso", "ho_so_phong", "ho_so_dotnopluu", "ho_so_dotnhapkho", "kho_vitri", "kho_hop",
        "kho_dichuyenhop", "khai_thac_phieuyeucau", "khai_thac_giaonhan", "khai_thac_bienbanhuhong", "khai_thac_dongbienban",
        "xet_huy_dotxethuy", "xet_huy_dongdanhmuc", "xet_huy_thanhvienhoidong", "xet_huy_tepdot", "xet_huy_ykiengiulai",
        "kiem_ke_dotkiemke", "kiem_ke_hopkiemke", "kiem_ke_dongkiemke", "dieu_chuyen_dotdieuchuyen",
        "dieu_chuyen_dongdieuchuyen", "danh_muc_bangdanhmuc", "danh_muc_nhomhoso", "danh_muc_loaihoso",
    ];

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("dbo");
        b.UseCollation("Vietnamese_100_CS_AS");
        CauHinh(b);
        b.Entity<PhienDangNhap>(e =>
        {
            e.ToTable("phien_dang_nhap");
            e.HasKey(x => x.MaBam);
            e.Property(x => x.MaBam).HasMaxLength(64);
            e.HasIndex(x => x.HetHan);
            e.HasIndex(x => x.NguoiDungId);
        });
        foreach (var loai in b.Model.GetEntityTypes())
        {
            if (loai.ClrType == typeof(Dictionary<string, object>)) continue;
            foreach (var p in loai.GetProperties()) p.SetColumnName(TenGoi.SangCot(p.Name));
            foreach (var p in loai.ClrType.GetProperties().Where(p => p.GetSetMethod() is null && loai.FindNavigation(p.Name) is null))
                b.Entity(loai.ClrType).Ignore(p.Name);
            if (BangCoTrigger.Contains(loai.GetTableName()))
                b.Entity(loai.ClrType).ToTable(t => t.HasTrigger("chan_" + loai.GetTableName()));
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<DateTime>().HaveConversion<SangUtc>().HaveColumnType("datetime2(6)");
        c.Properties<TimeOnly>().HaveColumnType("time(6)");
    }

    private sealed class SangUtc() : ValueConverter<DateTime, DateTime>(
        d => Gio.CatMicro(d), d => DateTime.SpecifyKind(d, DateTimeKind.Utc));

    // ---------------- Lưu: tự ghi giờ, tự tính cột tìm kiếm, tự ghi nhật ký ----------------

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ChangeTracker.DetectChanges();
        var ds = ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        if (ds.Count == 0) return 0;
        foreach (var e in ds) ChuanBi(e);
        ChangeTracker.DetectChanges();
        var viec = _hangLoat ? [] : NhatKyTuDong.Chup(this, ds);
        IDbContextTransaction? gd = null;
        if (viec.Count > 0 && Database.CurrentTransaction is null) gd = Database.BeginTransaction();
        try
        {
            var n = base.SaveChanges(acceptAllChangesOnSuccess);
            NhatKyTuDong.Ghi(this, viec);
            gd?.Commit();
            return n;
        }
        finally { gd?.Dispose(); }
    }

    private bool _hangLoat;

    /// <summary>Thêm nhiều dòng một lần, không ghi nhật ký từng dòng (nơi gọi ghi một dòng tóm tắt).</summary>
    public void ThemHangLoat<T>(IEnumerable<T> ds) where T : class
    {
        Set<T>().AddRange(ds);
        _hangLoat = true;
        try { SaveChanges(); }
        finally { _hangLoat = false; }
    }

    public override Task<int> SaveChangesAsync(bool a, CancellationToken c = default) => Task.FromResult(SaveChanges(a));

    private static void ChuanBi(EntityEntry e)
    {
        if (e.State == EntityState.Deleted) return;
        if (e.Entity is ITinhTruocKhiLuu t) t.TinhTruocKhiLuu();
        foreach (var p in e.Metadata.GetProperties())
        {
            if (p.PropertyInfo is null) continue;
            if (e.State == EntityState.Added && p.PropertyInfo.GetCustomAttribute<TuDongKhiTaoAttribute>() is not null
                && (DateTime)e.CurrentValues[p]! == default
                || p.PropertyInfo.GetCustomAttribute<TuDongKhiLuuAttribute>() is not null)
                p.PropertyInfo.SetValue(e.Entity, Gio.BayGio());
        }
    }

    // ---------------- Giao dịch và khóa ----------------

    /// <summary>Chạy trọn vẹn hoặc không gì cả; lồng nhau được (điểm lưu). Lỗi thì bỏ mọi thay đổi chưa ghi rồi ném tiếp.</summary>
    public T TronVen<T>(Func<T> viec)
    {
        if (Database.CurrentTransaction is { } gd)
        {
            var ten = "s" + Guid.NewGuid().ToString("N")[..20];
            gd.CreateSavepoint(ten);
            try { return viec(); }
            catch
            {
                HoanLai(gd, ten);
                throw;
            }
        }
        using var moi = Database.BeginTransaction();
        try
        {
            var kq = viec();
            moi.Commit();
            return kq;
        }
        catch { ChangeTracker.Clear(); throw; }
    }

    /// <summary>Về điểm lưu; các dòng đang giữ trong bộ nhớ đọc lại từ CSDL để trang báo lỗi hiện đúng dữ liệu đang có.</summary>
    private void HoanLai(IDbContextTransaction gd, string ten)
    {
        var ds = ChangeTracker.Entries().ToList();
        try
        {
            gd.RollbackToSavepoint(ten);
            foreach (var e in ds) if (e.State == EntityState.Added) e.State = EntityState.Detached;
            foreach (var e in ds) if (e.State != EntityState.Detached) e.Reload();
        }
        catch (Exception e) when (e is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { ChangeTracker.Clear(); }
        NguCanh.XoaBoNhoQuyen();
    }

    public void TronVen(Action viec) => TronVen(() => { viec(); return 0; });

    /// <summary>Khóa theo tên tới hết giao dịch hiện tại, để các việc cùng loại chạy lần lượt.</summary>
    public void Khoa(string ten)
    {
        if (Database.CurrentTransaction is null) throw new InvalidOperationException("Khóa phải nằm trong giao dịch.");
        var kq = new Microsoft.Data.SqlClient.SqlParameter("@kq", SqlDbType.Int) { Direction = ParameterDirection.Output };
        Database.ExecuteSqlRaw("EXEC @kq = sp_getapplock @Resource = @ten, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000",
            kq, new Microsoft.Data.SqlClient.SqlParameter("@ten", ten));
        if ((int)kq.Value < 0) throw new TimeoutException($"Không khóa được \"{ten}\" (mã {kq.Value}).");
    }

    /// <summary>Khóa dòng để sửa rồi đọc lại bản mới nhất từ CSDL (như SELECT ... FOR UPDATE). Trả về theo thứ tự id.</summary>
    public List<T> KhoaDong<T>(IEnumerable<long> ids) where T : class, IThucThe
    {
        var loai = Model.FindEntityType(typeof(T))!;
        var khoa = loai.FindPrimaryKey()!.Properties[0];
        var ra = new List<T>();
        foreach (var lo in ids.Distinct().Order().Chunk(1000))
        {
            var sql = $"SELECT * FROM [dbo].[{loai.GetTableName()}] WITH (UPDLOCK, ROWLOCK) WHERE [{khoa.GetColumnName()}] IN ({string.Join(',', lo)})";
#pragma warning disable EF1002 // tên bảng lấy từ mô hình, id là số nguyên
            ra.AddRange(Set<T>().FromSqlRaw(sql).AsTracking().ToList());
#pragma warning restore EF1002
        }
        foreach (var x in ra)
        {
            var e = Entry(x);
            if (e.State is EntityState.Unchanged or EntityState.Modified) e.Reload();
        }
        return [.. ra.OrderBy(x => (long)khoa.PropertyInfo!.GetValue(x)!)];
    }

    public T? KhoaMot<T>(long id) where T : class, IThucThe => KhoaDong<T>([id]).FirstOrDefault();
}

/// <summary>Có cột tính sẵn (ví dụ chuỗi tìm kiếm không dấu), tính lại trước mỗi lần lưu.</summary>
public interface ITinhTruocKhiLuu
{
    void TinhTruocKhiLuu();
}
