using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KhoHstl.DuLieu;

/// <summary>Cho lệnh "dotnet ef migrations add" lúc phát triển.</summary>
public sealed class KhoDbFactory : IDesignTimeDbContextFactory<KhoDb>
{
    public KhoDb CreateDbContext(string[] args) => new(CauHinhKetNoi("Server=localhost;Database=kho_hstl;Integrated Security=true").Options);

    public static DbContextOptionsBuilder<KhoDb> CauHinhKetNoi(string ketNoi, DbContextOptionsBuilder<KhoDb>? b = null) =>
        (b ?? new DbContextOptionsBuilder<KhoDb>()).UseLazyLoadingProxies().AddInterceptors(ChuyenKho.Chung, TimTheoKyTu.Chung).UseSqlServer(ketNoi, o => o.UseCompatibilityLevel(150)
            .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
}
