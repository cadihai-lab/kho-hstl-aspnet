using Microsoft.EntityFrameworkCore;

namespace KhoHstl.DuLieu;

public static class TruyVanXetHuy
{
    private static readonly string[] DangLamViec = [DotXetHuy.CacTrangThai.HOI_DONG, DotXetHuy.CacTrangThai.DA_HOP, DotXetHuy.CacTrangThai.DA_QUYET_DINH, DotXetHuy.CacTrangThai.DA_BAN_GIAO];

    /// <summary>Tư cách thành viên Hội đồng còn hiệu lực của một tài khoản, ở các đợt đã trình và chưa kết thúc. Quyền xem đi theo đợt:
    /// Hội đồng tự giải thể khi xong việc (QĐ 424 Đ17 k1) thì hết quyền xem.</summary>
    public static IQueryable<ThanhVienHoiDong> ThamGia(this IQueryable<ThanhVienHoiDong> q, long nguoiDungId) =>
        q.Where(t => t.NguoiDungId == nguoiDungId && t.ConHieuLuc && DangLamViec.Contains(t.Dot.TrangThai));
}
