using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace KhoHstl.DuLieu;

/// <summary>Khi đang thực hành (NguCanh.KhoThu có giá trị), mọi lệnh SQL đi vào kho thử của người đó thay vì kho thật. Mọi bảng trong lệnh đều
/// ghi rõ [dbo]. nên không có đường lùi sang kho thật: bảng không có trong kho thử thì báo lỗi.</summary>
public sealed class ChuyenKho : DbCommandInterceptor
{
    public static readonly ChuyenKho Chung = new();

    private static void Doi(DbCommand c, CommandEventData e)
    {
        if (e.Context is KhoDb { NguCanh.KhoThu: { } kho }) c.CommandText = c.CommandText.Replace("[dbo].", $"[{NghiepVu.KhoThu.HopLe(kho)}].");
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand c, CommandEventData e, InterceptionResult<DbDataReader> r) { Doi(c, e); return r; }
    public override InterceptionResult<int> NonQueryExecuting(DbCommand c, CommandEventData e, InterceptionResult<int> r) { Doi(c, e); return r; }
    public override InterceptionResult<object> ScalarExecuting(DbCommand c, CommandEventData e, InterceptionResult<object> r) { Doi(c, e); return r; }
}
