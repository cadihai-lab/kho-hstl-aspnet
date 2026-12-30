namespace KhoHstl.DuLieu;

/// <summary>Thứ tự sắp xếp mặc định của từng bảng. SQL Server xếp NULL lên đầu khi tăng dần nên các cột có NULL được đẩy xuống cuối.</summary>
public static class ThuTu
{
    public static IQueryable<T> ThuTuMacDinh<T>(this IQueryable<T> q) where T : class, IThucThe
    {
        object kq = q switch
        {
        IQueryable<DonVi> x => x.OrderBy(a => a.ThuTu).ThenBy(a => a.Ma),
        IQueryable<NguoiDung> x => x.OrderBy(a => a.Username),
        IQueryable<Quyen> x => x.OrderBy(a => a.Nhom).ThenBy(a => a.Ma),
        IQueryable<VaiTro> x => x.OrderBy(a => a.Ten),
        IQueryable<PhanCong> x => x.OrderByDescending(a => a.TuNgay).ThenByDescending(a => a.Id),
        IQueryable<NhatKyHeThong> x => x.OrderByDescending(a => a.Id),
        IQueryable<BangDanhMuc> x => x.OrderByDescending(a => a.HieuLucTu).ThenByDescending(a => a.Id),
        IQueryable<NhomHoSo> x => x.OrderByDescending(a => a.Bang.HieuLucTu).ThenByDescending(a => a.BangId).ThenBy(a => a.ThuTu),
        IQueryable<LoaiHoSo> x => x.OrderByDescending(a => a.Bang.HieuLucTu).ThenByDescending(a => a.BangId).ThenBy(a => a.Stt),
        IQueryable<ViTri> x => x.OrderBy(a => a.Ma),
        IQueryable<Hop> x => x.OrderBy(a => a.Ma),
        IQueryable<DiChuyenHop> x => x.OrderByDescending(a => a.ThoiDiem).ThenByDescending(a => a.Id),
        IQueryable<SoRaVaoKho> x => x.OrderBy(a => a.Ngay).ThenBy(a => a.GioVao).ThenBy(a => a.Id),
        IQueryable<SoBanGiaoChiaKhoa> x => x.OrderBy(a => a.ThoiGian).ThenBy(a => a.Id),
        IQueryable<Phong> x => x.OrderBy(a => a.So),
        IQueryable<DotNopLuu> x => x.OrderByDescending(a => a.NgayTao).ThenByDescending(a => a.Id),
        IQueryable<DotNhapKho> x => x.OrderByDescending(a => a.NgayTao).ThenByDescending(a => a.Id),
        IQueryable<HoSo> x => x.OrderBy(a => a.PhongId == null ? 1 : 0).ThenBy(a => a.Phong!.So).ThenBy(a => a.HoSoSo == null ? 1 : 0).ThenBy(a => a.HoSoSo).ThenBy(a => a.Id),
        IQueryable<VanBanHoSo> x => x.OrderBy(a => a.Stt).ThenBy(a => a.Id),
        IQueryable<DeXuatXoa> x => x.OrderByDescending(a => a.Id),
        IQueryable<PhieuYeuCau> x => x.OrderByDescending(a => a.NgayTao).ThenByDescending(a => a.Id),
        IQueryable<GiaoNhan> x => x.OrderBy(a => a.ThoiGianGiao).ThenBy(a => a.Id),
        IQueryable<BienBanHuHong> x => x.OrderByDescending(a => a.Ngay).ThenByDescending(a => a.Id),
        IQueryable<DongBienBan> x => x.OrderBy(a => a.Id),
        IQueryable<DotXetHuy> x => x.OrderByDescending(a => a.NgayTao).ThenByDescending(a => a.Id),
        IQueryable<DongDanhMuc> x => x.OrderByDescending(a => a.Dot.NgayTao).ThenByDescending(a => a.DotId).ThenBy(a => a.Id),
        IQueryable<ThanhVienHoiDong> x => x.OrderByDescending(a => a.Dot.NgayTao).ThenByDescending(a => a.DotId).ThenBy(a => a.VaiTro).ThenBy(a => a.Id),
        IQueryable<TepDot> x => x.OrderByDescending(a => a.Dot.NgayTao).ThenByDescending(a => a.DotId).ThenBy(a => a.Loai).ThenByDescending(a => a.ThoiDiem),
        IQueryable<DotKiemKe> x => x.OrderByDescending(a => a.NgayTao).ThenByDescending(a => a.Id),
        IQueryable<HopKiemKe> x => x.OrderByDescending(a => a.Dot.NgayTao).ThenByDescending(a => a.DotId).ThenBy(a => a.HopId == null ? 1 : 0).ThenBy(a => a.Hop!.Ma).ThenBy(a => a.ViTri.Ma),
        IQueryable<DongKiemKe> x => x.OrderBy(a => a.HopKiemKeId).ThenByDescending(a => a.TheoHeThong).ThenBy(a => a.HoSo!.HoSoSo == null ? 1 : 0).ThenBy(a => a.HoSo!.HoSoSo).ThenBy(a => a.Id),
        IQueryable<DotDieuChuyen> x => x.OrderByDescending(a => a.NgayTao).ThenByDescending(a => a.Id),
        IQueryable<DongDieuChuyen> x => x.OrderByDescending(a => a.Dot.NgayTao).ThenByDescending(a => a.DotId).ThenBy(a => a.Id),
        _ => q,
        };
        return (IQueryable<T>)kq;
    }
}
