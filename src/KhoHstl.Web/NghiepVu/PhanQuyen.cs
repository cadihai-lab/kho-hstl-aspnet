using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.NghiepVu;

/// <summary>Kiểm tra quyền theo nguyên tắc tối thiểu: vai trò × phạm vi đơn vị × thời hạn. Cờ is_superuser không mang quyền nghiệp
/// vụ: mọi quyền phải đến từ một phân công vai trò còn hiệu lực.</summary>
public static class PhanQuyen
{
    public const string QUAN_LY_DON_VI = "he_thong.quan_ly_don_vi";
    public const string QUAN_LY_NGUOI_DUNG = "he_thong.quan_ly_nguoi_dung";
    public const string QUAN_LY_VAI_TRO = "he_thong.quan_ly_vai_tro";
    public const string XEM_NHAT_KY = "he_thong.xem_nhat_ky";

    /// <summary>Phân công còn hiệu lực. Trong một yêu cầu web chỉ đọc CSDL một lần cho mỗi người; phân công, quyền của vai trò hoặc
    /// cây đơn vị đổi giữa chừng thì bộ nhớ tự xóa.</summary>
    public static List<PhanCong> PhanCongHieuLuc(this KhoDb db, NguoiDung? nd)
    {
        if (nd is null || !nd.IsActive) return [];
        var (ngay, id) = (Gio.HomNay(), nd.Id);
        if (db.NguCanh.BoNhoPhanCong.TryGetValue((id, ngay), out var ds)) return ds;
        return db.NguCanh.BoNhoPhanCong[(id, ngay)] = [.. db.PhanCong
            .Where(p => p.NguoiDungId == id && p.TuNgay <= ngay && p.ThoiDiemKetThuc == null && (p.DenNgay == null || p.DenNgay >= ngay))
            .Include(p => p.VaiTro).ThenInclude(v => v.DsQuyen).Include(p => p.DonViPhamVi).ThuTuMacDinh()];
    }

    /// <summary>Id các đơn vị thuộc dv. Mỗi chi nhánh là một khối riêng: phạm vi chi nhánh không gồm chi nhánh cấp dưới; Hội sở và
    /// chi nhánh chứa nó là cùng một khối.</summary>
    private static HashSet<long> DonViCon(KhoDb db, DonVi dv)
    {
        if (db.NguCanh.BoNhoDonViCon.TryGetValue(dv.Id, out var ds)) return ds;
        return db.NguCanh.BoNhoDonViCon[dv.Id] = dv.Loai is DonVi.CacLoai.CHI_NHANH or DonVi.CacLoai.HOI_SO
            ? dv.ChiNhanh().DsIdCuaChiNhanh(db) : dv.DsIdHauDue(db);
    }

    /// <summary>null: có quyền toàn chi nhánh; ngược lại tập id đơn vị được phép (rỗng: không có quyền).</summary>
    public static HashSet<long>? PhamVi(this KhoDb db, NguoiDung? nd, string maQuyen)
    {
        var ds = new HashSet<long>();
        foreach (var pc in db.PhanCongHieuLuc(nd))
        {
            if (!pc.VaiTro.DsQuyen.Any(q => q.Ma == maQuyen)) continue;
            if (pc.DonViPhamViId is not { } dv) return null;
            ds.Add(dv);
            if (pc.BaoGomDonViCon) ds.UnionWith(DonViCon(db, pc.DonViPhamVi!));
        }
        return ds;
    }

    /// <summary>Hợp phạm vi của nhiều quyền.</summary>
    public static HashSet<long>? PhamViHopNhat(this KhoDb db, NguoiDung? nd, params string[] dsQuyen)
    {
        var ds = new HashSet<long>();
        foreach (var ma in dsQuyen)
        {
            if (db.PhamVi(nd, ma) is not { } pv) return null;
            ds.UnionWith(pv);
        }
        return ds;
    }

    public static bool CoQuyen(this KhoDb db, NguoiDung? nd, string maQuyen) => db.PhamVi(nd, maQuyen) is null or { Count: > 0 };

    /// <summary>Có quyền và đơn vị nằm trong phạm vi được giao. donViId = null: chỉ cần có quyền ở bất kỳ phạm vi nào.</summary>
    public static bool CoQuyen(this KhoDb db, NguoiDung? nd, string maQuyen, long? donViId) =>
        db.PhamVi(nd, maQuyen) is not { } pv || pv.Count > 0 && (donViId is null || pv.Contains(donViId.Value));

    public static IQueryable<DonVi> DonViTrongPhamVi(this KhoDb db, NguoiDung? nd, string maQuyen) =>
        db.PhamVi(nd, maQuyen) is { } pv ? db.DonVi.Where(d => pv.Contains(d.Id)) : db.DonVi;

    public static HashSet<string> DanhSachMaQuyen(this KhoDb db, NguoiDung? nd) =>
        [.. db.PhanCongHieuLuc(nd).SelectMany(p => p.VaiTro.DsQuyen).Select(q => q.Ma)];
}
