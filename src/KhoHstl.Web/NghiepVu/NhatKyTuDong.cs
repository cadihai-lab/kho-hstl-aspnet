using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace KhoHstl.NghiepVu;

/// <summary>Tự ghi nhật ký khi thêm hoặc sửa các bảng được theo dõi. Lệnh cập nhật hàng loạt (ExecuteUpdate) không ghi ở đây.</summary>
public static class NhatKyTuDong
{
    private static readonly HashSet<string> TruongAn = ["password"];
    private static readonly HashSet<string> TruongBoQua = ["ngay_cap_nhat", "last_login", "so_lan_dang_nhap_sai", "khoa_den"];

    /// <summary>Bảng được theo dõi và tên ghi trong nhật ký (giữ như bản cũ).</summary>
    private static readonly Dictionary<Type, string> TheoDoi = new()
    {
        [typeof(DonVi)] = "to_chuc.DonVi", [typeof(NguoiDung)] = "tai_khoan.NguoiDung", [typeof(VaiTro)] = "tai_khoan.VaiTro",
        [typeof(PhanCong)] = "tai_khoan.PhanCong", [typeof(BangDanhMuc)] = "danh_muc.BangDanhMuc",
        [typeof(LoaiHoSo)] = "danh_muc.LoaiHoSo", [typeof(ViTri)] = "kho.ViTri", [typeof(Hop)] = "kho.Hop",
        [typeof(Phong)] = "ho_so.Phong", [typeof(HoSo)] = "ho_so.HoSo", [typeof(DotNopLuu)] = "ho_so.DotNopLuu",
        [typeof(DotNhapKho)] = "ho_so.DotNhapKho", [typeof(PhieuYeuCau)] = "khai_thac.PhieuYeuCau",
        [typeof(GiaoNhan)] = "khai_thac.GiaoNhan", [typeof(BienBanHuHong)] = "khai_thac.BienBanHuHong",
        [typeof(DotXetHuy)] = "xet_huy.DotXetHuy", [typeof(DongDanhMuc)] = "xet_huy.DongDanhMuc",
        [typeof(ThanhVienHoiDong)] = "xet_huy.ThanhVienHoiDong", [typeof(YKienGiuLai)] = "xet_huy.YKienGiuLai",
        [typeof(TepDot)] = "xet_huy.TepDot", [typeof(DotKiemKe)] = "kiem_ke.DotKiemKe", [typeof(HopKiemKe)] = "kiem_ke.HopKiemKe",
        [typeof(DongKiemKe)] = "kiem_ke.DongKiemKe", [typeof(DotDieuChuyen)] = "dieu_chuyen.DotDieuChuyen",
        [typeof(DongDieuChuyen)] = "dieu_chuyen.DongDieuChuyen",
    };

    public sealed record Viec(EntityEntry Dong, string Ten, bool Moi, Dictionary<string, object?>? Truoc, Dictionary<string, object?>? Sau);

    /// <summary>Tên bảng ghi trong nhật ký, kể cả bảng không tự theo dõi.</summary>
    public static string TenBang(Type t) => TheoDoi.GetValueOrDefault(t) ?? (t.Name switch
    {
        nameof(NhomHoSo) => "danh_muc.", nameof(VanBanHoSo) or nameof(ChungTuKetThuc) or nameof(DeXuatXoa) => "ho_so.", nameof(DongBienBan) => "khai_thac.", _ => "kho.",
    }) + t.Name;

    public static List<Viec> Chup(KhoDb db, List<EntityEntry> ds)
    {
        var ra = new List<Viec>();
        foreach (var e in ds)
        {
            if (!TheoDoi.TryGetValue(e.Metadata.ClrType, out var ten)) continue;
            if (e.State == EntityState.Added) { ra.Add(new(e, ten, true, null, null)); continue; }
            if (e.State != EntityState.Modified) continue;
            Dictionary<string, object?> truoc = [], sau = [];
            foreach (var p in e.Properties)
            {
                if (!p.IsModified || Equals(p.OriginalValue, p.CurrentValue)) continue;
                var t = TenTruong(p);
                if (TruongAn.Contains(t) || TruongBoQua.Contains(t)) continue;
                truoc[t] = GiaTri(p, p.OriginalValue);
                sau[t] = GiaTri(p, p.CurrentValue);
            }
            if (sau.Count > 0) ra.Add(new(e, ten, false, truoc, sau));
        }
        return ra;
    }

    public static void Ghi(KhoDb db, List<Viec> ds)
    {
        foreach (var v in ds)
        {
            var sau = v.Sau ?? AnhChup(v.Dong);
            if (v.Dong.Entity is PhanCong or DonVi) db.NguCanh.XoaBoNhoQuyen();
            db.Ghi(v.Moi ? NhatKyHeThong.CacHanhDong.TAO : NhatKyHeThong.CacHanhDong.SUA, db.NguCanh.NguoiDung,
                doiTuong: v.Ten, doiTuongId: KhoaChinh(v.Dong), moTa: MoTa(v.Dong), truoc: v.Truoc, sau: sau);
        }
    }

    private static string MoTa(EntityEntry e)
    {
        var (t, s) = (e.Metadata.ClrType, e.Entity.ToString() ?? "");
        return s.StartsWith(t.Namespace!) ? $"{t.Name} object ({KhoaChinh(e)})" : s; // bảng không có tên gọi riêng
    }

    /// <summary>Mọi cột của một dòng, trừ mật khẩu. Khóa ngoại ghi theo tên trường (don_vi), không phải tên cột (don_vi_id).</summary>
    public static Dictionary<string, object?> AnhChup(EntityEntry e)
    {
        var d = new Dictionary<string, object?>();
        foreach (var p in e.Properties)
        {
            var t = TenTruong(p);
            if (!TruongAn.Contains(t)) d[t] = GiaTri(p, p.CurrentValue);
        }
        if (e.Entity is VaiTro vt) d["quyen"] = vt.DsQuyen.Select(q => q.Id).Order().ToList();
        if (e.Entity is PhieuYeuCau ph) d["ho_so"] = ph.DsHoSo.Select(h => h.Id).Order().ToList();
        if (e.Entity is NguoiDung) (d["groups"], d["user_permissions"]) = (new List<long>(), new List<long>());
        return d;
    }

    private static object? KhoaChinh(EntityEntry e) => e.Property(e.Metadata.FindPrimaryKey()!.Properties[0].Name).CurrentValue;

    private static string TenTruong(PropertyEntry p)
    {
        var t = p.Metadata.GetColumnName();
        return p.Metadata.IsForeignKey() && t.EndsWith("_id") ? t[..^3] : t;
    }

    private static readonly HashSet<string> CotJson = ["so_do", "nguoi_da_sua"];

    private static object? GiaTri(PropertyEntry p, object? v)
    {
        if (v is not string s) return v;
        var cot = p.Metadata.GetColumnName();
        return CotJson.Contains(cot) ? ChuanHoaJson.Doc(s) : cot.StartsWith("tim_kiem") ? TimKiem.BoDanhDau(s) : s;
    }
}
