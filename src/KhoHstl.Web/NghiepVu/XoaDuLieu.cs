using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;
using Ban = System.Collections.Generic.Dictionary<string, object?>;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Xóa bản nháp và xóa dữ liệu của quản trị (chi nhánh yêu cầu 22/12/2026).
/// - Bản nháp, đợt đã dừng, đã hủy, phiếu không được duyệt: người có quyền lập loại dữ liệu đó xóa được.
/// - Đã được phê duyệt, ban hành, xác nhận: khóa với mọi người, trừ người có quyền "he_thong.xoa_tat_ca", trong phạm vi đơn vị
///   được giao. Phải ghi lý do.
/// - Hồ sơ và đợt nộp lưu: đánh dấu đã xóa, dữ liệu vẫn giữ. Các loại khác: xóa hẳn khỏi CSDL; toàn bộ nội dung đã xóa được
///   chép vào một dòng nhật ký "Xóa". Nhật ký hệ thống không ai xóa được.
/// </summary>
public static partial class XoaDuLieu
{
    public const string XOA_TAT_CA = "he_thong.xoa_tat_ca";

    /// <summary>Một loại dữ liệu xóa được.</summary>
    public abstract class Loai
    {
        public required string Ten { get; init; }
        public required string TrangDs { get; init; }
        /// <summary>Chỉ đánh dấu đã xóa.</summary>
        public bool GiuDuLieu { get; init; }
        public string Nhom { get; init; } = "Nghiệp vụ";
        internal abstract Type Bang { get; }
        /// <summary>Còn là bản nháp, chưa ai phê duyệt.</summary>
        internal abstract bool LaNhap(object o);
        /// <summary>Chưa được phê duyệt và không còn ai đang xử lý: người lập tự xóa được, không phải ghi lý do.</summary>
        public abstract bool ChuaDuyet(object o);
        public abstract List<string> HeQua(KhoDb db, object o);
        /// <summary>Lý do chưa xóa được; null nếu xóa được.</summary>
        public abstract string? Chan(KhoDb db, object o);
        internal abstract bool QuyenNhap(KhoDb db, NguoiDung nd, object o);
        internal abstract Ban ThucHien(KhoDb db, object o, NguoiDung nd);
        /// <summary>Dòng chưa bị xóa; donVi: chỉ dòng thuộc các đơn vị này (quản trị được giao theo đơn vị).</summary>
        internal abstract IQueryable<IThucThe> Con(KhoDb db, HashSet<long>? donVi = null, string tim = "", IReadOnlyCollection<long>? ids = null);
        internal abstract List<IThucThe> Khoa(KhoDb db, IEnumerable<long> ids);
    }

    private sealed class Loai<T> : Loai where T : class, IThucThe
    {
        public required Func<KhoDb, T, NguoiDung, Ban> Xoa { get; init; }
        public Func<HashSet<long>, KhoDb, Expression<Func<T, bool>>> PhamVi { get; init; } = (_, _) => _ => false;
        public Func<KhoDb, T, List<string>> He { get; init; } = (_, _) => [];
        public Func<KhoDb, T, string?> LyDoChan { get; init; } = (_, _) => null;
        public Func<T, bool> Nhap { get; init; } = _ => false;
        /// <summary>Đã dừng, đã hủy hoặc không được duyệt: xóa như bản nháp.</summary>
        public Func<T, bool> Dung { get; init; } = _ => false;
        public Func<KhoDb, NguoiDung, T, bool> Quyen { get; init; } = (_, _, _) => false;
        public Func<string, Expression<Func<T, bool>>>? Tim { get; init; }
        public Func<IQueryable<T>, IQueryable<T>> KemTheo { get; init; } = q => q;
        /// <summary>Lọc bỏ dòng đã xóa rồi.</summary>
        public Expression<Func<T, bool>>? ConLai { get; init; }

        internal override Type Bang => typeof(T);
        internal override bool LaNhap(object o) => Nhap((T)o);
        public override bool ChuaDuyet(object o) => Nhap((T)o) || Dung((T)o);
        public override List<string> HeQua(KhoDb db, object o) => He(db, (T)o);
        public override string? Chan(KhoDb db, object o) => LyDoChan(db, (T)o);
        internal override bool QuyenNhap(KhoDb db, NguoiDung nd, object o) => Quyen(db, nd, (T)o);
        internal override Ban ThucHien(KhoDb db, object o, NguoiDung nd) => Xoa(db, (T)o, nd);
        internal override List<IThucThe> Khoa(KhoDb db, IEnumerable<long> ids) => [.. db.KhoaDong<T>(ids)];

        internal override IQueryable<IThucThe> Con(KhoDb db, HashSet<long>? donVi, string tim, IReadOnlyCollection<long>? ids)
        {
            var q = KemTheo(db.Set<T>());
            if (ConLai is not null) q = q.Where(ConLai);
            if (donVi is not null) q = q.Where(PhamVi(donVi, db));
            if (tim != "")
            {
                var dk = Tim!(tim);
                if (tim.Length < 10 && tim.All(char.IsAsciiDigit)) dk = Hoac(dk, TheoId<T>([long.Parse(tim, CultureInfo.InvariantCulture)]));
                q = q.Where(dk);
            }
            if (ids is not null) q = q.Where(TheoId<T>(ids));
            return q.OrderByDescending(x => EF.Property<long>(x, "Id"));
        }
    }

    private static Expression<Func<T, bool>> TheoId<T>(IReadOnlyCollection<long> ids) where T : class { var ds = ids.ToList(); return x => ds.Contains(EF.Property<long>(x, "Id")); }

    private static Expression<Func<T, bool>> Hoac<T>(Expression<Func<T, bool>> a, Expression<Func<T, bool>> b) =>
        Expression.Lambda<Func<T, bool>>(Expression.OrElse(a.Body, new Thay(b.Parameters[0], a.Parameters[0]).Visit(b.Body)), a.Parameters);

    private sealed class Thay(ParameterExpression cu, ParameterExpression moi) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression n) => n == cu ? moi : n;
    }

    // ---------------- Công cụ chung ----------------

    /// <summary>Mở khóa trigger chặn xóa ở CSDL, chỉ trong khối này.</summary>
    private static T ChoPhepXoa<T>(KhoDb db, Func<T> viec)
    {
        db.Database.ExecuteSqlRaw("EXEC sp_set_session_context N'cho_xoa', N'1'");
        try { return viec(); }
        finally { db.Database.ExecuteSqlRaw("EXEC sp_set_session_context N'cho_xoa', NULL"); }
    }

    private static Ban Chup(KhoDb db, object o) => NhatKyTuDong.AnhChup(db.Entry(o));
    private static List<Ban> Chup<T>(KhoDb db, IQueryable<T> q) where T : class, IThucThe => [.. q.ThuTuMacDinh().ToList().Select(o => Chup(db, o))];

    /// <summary>Tập các dòng sẽ xóa hẳn, chép nội dung trước. Gọi theo thứ tự con trước cha.</summary>
    private static Ban Xoa<T>(this Ban ra, KhoDb db, IQueryable<T> q) where T : class, IThucThe
    {
        var ds = q.ThuTuMacDinh().ToList();
        if (ds.Count > 0) ra[NhatKyTuDong.TenBang(typeof(T))] = ds.Select(o => Chup(db, o)).ToList();
        q.ExecuteDelete();
        foreach (var o in ds) db.Entry(o).State = EntityState.Detached;
        return ra;
    }

    /// <summary>Những chỗ còn trỏ tới một dòng dữ liệu gốc (đơn vị, vị trí, hộp, phông, người dùng), theo thứ tự các chức năng.</summary>
    private static readonly Dictionary<Type, string> NoiTro = new()
    {
        [typeof(Hop)] = "HoSo.Hop HopKiemKe.Hop DotDieuChuyen.TuHop DotDieuChuyen.DenHop DongDieuChuyen.HopCu",
        [typeof(ViTri)] = "ViTri.ViTriCha ViTri.Kho Hop.ViTri DiChuyenHop.TuViTri DiChuyenHop.DenViTri SoRaVaoKho.Kho SoBanGiaoChiaKhoa.Kho HoSo.ViTri DotKiemKe.PhamVi HopKiemKe.ViTri",
        [typeof(Phong)] = "HoSo.Phong DotXetHuy.Phong",
        [typeof(DonVi)] = "DonVi.DonViCha NguoiDung.DonVi PhanCong.DonViPhamVi ViTri.DonViQuanLy Hop.DonVi Phong.DonVi DotNopLuu.DonVi HoSo.DonVi PhieuYeuCau.DonVi DotXetHuy.ChiNhanh DotDieuChuyen.TuDonVi DotDieuChuyen.DenDonVi DongDieuChuyen.DonViCu",
        [typeof(NguoiDung)] = "NhatKyHeThong.NguoiDung BangDanhMuc.NguoiNhapCuoi BangDanhMuc.NguoiTao BangDanhMuc.NguoiGhiNhan Hop.NguoiTao DiChuyenHop.NguoiThucHien SoRaVaoKho.NguoiGhi SoRaVaoKho.NguoiDuyet SoBanGiaoChiaKhoa.NguoiGhi SoBanGiaoChiaKhoa.NguoiNhan DotNopLuu.NguoiLap DotNopLuu.NguoiGui DotNopLuu.NguoiTiepNhan DotNopLuu.NguoiKiemSoat DotNopLuu.NguoiDuyet DotNhapKho.NguoiBanGiao DotNhapKho.NguoiNhan HoSo.NguoiTao VanBanHoSo.NguoiGhi ChungTuKetThuc.NguoiLap DeXuatXoa.NguoiDeXuat DeXuatXoa.NguoiDuyet PhieuYeuCau.NguoiLap PhieuYeuCau.NguoiSuDung PhieuYeuCau.NguoiKiemTra PhieuYeuCau.NguoiDuyet GiaoNhan.NguoiGiao GiaoNhan.NguoiNhanLai BienBanHuHong.NguoiLap DotXetHuy.NguoiLap DongDanhMuc.NguoiThem ThanhVienHoiDong.NguoiDung ThanhVienHoiDong.NguoiGhi TepDot.NguoiTai DotKiemKe.NguoiLap HopKiemKe.NguoiKiem DotDieuChuyen.NguoiLap DotDieuChuyen.NguoiXacNhan",
    };

    /// <summary>Câu báo khi còn dữ liệu gắn với dòng này; null nếu không còn.</summary>
    private static string? ChanThamChieu<T>(KhoDb db, long id, string goiY) where T : class
    {
        var ds = new List<string>();
        foreach (var noi in NoiTro[typeof(T)].Split(' ').Select(x => x.Split('.')))
        {
            var bang = db.Model.GetEntityTypes().First(e => e.ClrType.Name == noi[0]);
            var cot = bang.FindProperty(noi[1] + "Id")!.GetColumnName();
#pragma warning disable EF1002 // tên bảng, tên cột lấy từ mô hình
            var n = db.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS Value FROM [dbo].[{bang.GetTableName()}] WHERE [{cot}] = {{0}}", id).Single();
#pragma warning restore EF1002
            if (n > 0) ds.Add($"{GiaoDien.TruongDuLieu.TenBang(bang.ClrType)} ({n})");
        }
        ds = [.. ds.Distinct()];
        return ds.Count == 0 ? null : "Còn dữ liệu gắn với mục này: " + string.Join(", ", ds.Take(6)) + (ds.Count > 6 ? ", …" : "") + $". Xóa hoặc chuyển các dữ liệu đó trước, hoặc {goiY}.";
    }

    // ---------------- Danh mục hồ sơ ----------------

    private static BangDanhMuc? DanhMucKhoiPhuc(KhoDb db, BangDanhMuc b) => b.TrangThai == BangDanhMuc.CacTrangThai.HIEU_LUC && b.ThayTheId is { } id
        && db.BangDanhMuc.Find(id) is { TrangThai: BangDanhMuc.CacTrangThai.HET_HIEU_LUC } cu ? cu : null;

    private static List<string> DanhMucHeQua(KhoDb db, BangDanhMuc b)
    {
        List<string> kq = [$"{db.LoaiHoSo.Count(r => r.BangId == b.Id)} dòng trong danh mục bị xóa theo."];
        if (db.HoSo.Count(h => h.LoaiHoSo!.BangId == b.Id) is > 0 and var n) kq.Add($"{n} hồ sơ đang gắn mục của danh mục này: vẫn giữ nguyên thời hạn bảo quản, chỉ bỏ liên kết tới mục.");
        if (b.TrangThai == BangDanhMuc.CacTrangThai.HIEU_LUC)
            kq.Add(DanhMucKhoiPhuc(db, b) is { } cu ? $"Danh mục theo QĐ {cu.SoQuyetDinh} có hiệu lực trở lại."
                : "Sau khi xóa sẽ không còn danh mục nào đang hiệu lực: các phòng chưa mở được hồ sơ mới.");
        return kq;
    }

    private static Ban DanhMucXoa(KhoDb db, BangDanhMuc b, NguoiDung nd)
    {
        var lienKet = new Ban();
        foreach (var loai in db.LoaiHoSo.Where(r => r.BangId == b.Id && db.HoSo.Any(h => h.LoaiHoSoId == r.Id)).Select(r => new { r.Id, r.Ma }).ToList())
        {
            var q = db.HoSo.Where(h => h.LoaiHoSoId == loai.Id);
            lienKet[loai.Ma] = q.Select(h => h.Id).Order().ToList();
            var canCu = $"Mục {loai.Ma} theo QĐ {b.SoQuyetDinh} (danh mục đã xóa)";
            if (canCu.Length > 300) canCu = canCu[..300];
            q.Where(h => h.ThoiHanCanCu == "").ExecuteUpdate(s => s.SetProperty(h => h.ThoiHanCanCu, canCu));
            q.ExecuteUpdate(s => s.SetProperty(h => h.LoaiHoSoId, (long?)null));
        }
        var cu = DanhMucKhoiPhuc(db, b);
        if (cu is not null) db.BangDanhMuc.Where(x => x.Id == cu.Id).ExecuteUpdate(s => s.SetProperty(x => x.TrangThai, BangDanhMuc.CacTrangThai.HIEU_LUC));
        db.BangDanhMuc.Where(x => x.ThayTheId == b.Id).ExecuteUpdate(s => s.SetProperty(x => x.ThayTheId, (long?)null));
        var kq = new Ban().Xoa(db, db.LoaiHoSo.Where(r => r.BangId == b.Id)).Xoa(db, db.NhomHoSo.Where(n => n.BangId == b.Id)).Xoa(db, db.BangDanhMuc.Where(x => x.Id == b.Id));
        if (lienKet.Count > 0) kq["ho_so_da_go_lien_ket"] = lienKet;
        if (cu is not null) kq["danh_muc_hieu_luc_tro_lai"] = cu.Id;
        return kq;
    }

    // ---------------- Hồ sơ, nộp lưu, nhập kho ----------------

    private static readonly string[] PhieuDangGiao = [PhieuYeuCau.CacTrangThai.DA_DUYET, PhieuYeuCau.CacTrangThai.DANG_SU_DUNG];

    private static string? HoSoChan(KhoDb db, HoSo h)
    {
        if (db.PhieuYeuCau.Where(p => PhieuDangGiao.Contains(p.TrangThai) && p.DsHoSo.Any(x => x.Id == h.Id)).ThuTuMacDinh().Select(p => (long?)p.Id).FirstOrDefault() is { } p)
            return $"Hồ sơ đang giao theo phiếu yêu cầu số {p}. Nhận lại hồ sơ hoặc xóa phiếu đó trước.";
        var mot = db.HoSo.Where(x => x.Id == h.Id);
        if (mot.DangXetHuy().Any()) return "Hồ sơ đang nằm trong một đợt xét hủy chưa xong. Bỏ hồ sơ ra hoặc xóa đợt xét hủy đó trước.";
        return mot.DangDieuChuyen().Any() ? "Hồ sơ đang nằm trong một đợt điều chuyển chưa xong. Bỏ hồ sơ ra hoặc xóa đợt điều chuyển đó trước." : null;
    }

    private static List<string> HoSoHeQua(KhoDb db, HoSo h)
    {
        List<string> kq = ["Hồ sơ không còn trong mọi danh sách, tìm kiếm và thống kê. Dữ liệu và mục lục vẫn giữ trong hệ thống."];
        if (h.HopId is not null || h.ViTriId is not null) kq.Add($"Hồ sơ rời khỏi nơi đặt {h.MaNoiDat}. Hồ sơ giấy ngoài kho phải tự lấy ra.");
        return kq;
    }

    private static Ban HoSoXoa(KhoDb db, HoSo h, NguoiDung nd)
    {
        var truoc = Chup(db, h);
        (h.TrangThai, h.HopId, h.ViTriId) = (HS.HUY_NHAP, null, null);
        if (h.DotNhapKho?.TrangThai == DotNhapKho.CacTrangThai.NHAP) h.DotNhapKhoId = null;
        db.SaveChanges();
        db.DeXuatXoa.Where(d => d.HoSoId == h.Id && d.TrangThai == DeXuatXoa.CacTrangThai.CHO_DUYET)
            .ExecuteUpdate(s => s.SetProperty(d => d.TrangThai, DeXuatXoa.CacTrangThai.DA_DUYET).SetProperty(d => d.NguoiDuyetId, nd.Id));
        return new() { ["ho_so.HoSo"] = new List<Ban> { truoc } };
    }

    private static readonly string[] ChuaDuyetNopLuu = [HS.NHAP, HS.CHO_TIEP_NHAN];

    /// <summary>(hồ sơ phòng đã lập xong: trở về danh sách đang lập, hồ sơ nhập thẳng trong đợt: xóa theo, đã duyệt: giữ).</summary>
    private static (IQueryable<HoSo> Ve, IQueryable<HoSo> Xoa, IQueryable<HoSo> Giu) NopLuuChia(KhoDb db, long dotId)
    {
        var chua = db.HoSo.Where(h => h.DotNopLuuId == dotId && ChuaDuyetNopLuu.Contains(h.TrangThai));
        return (chua.Where(h => db.ChungTuKetThuc.Any(c => c.HoSoId == h.Id)), chua.Where(h => !db.ChungTuKetThuc.Any(c => c.HoSoId == h.Id)),
            db.HoSo.Where(h => h.DotNopLuuId == dotId && h.TrangThai != HS.HUY_NHAP && !ChuaDuyetNopLuu.Contains(h.TrangThai)));
    }

    private static List<string> NopLuuHeQua(KhoDb db, DotNopLuu d)
    {
        var (qVe, qXoa, qGiu) = NopLuuChia(db, d.Id);
        var kq = new List<string>();
        if (qXoa.Count() is > 0 and var xoa) kq.Add($"{xoa} hồ sơ nhập thẳng trong đợt bị xóa theo.");
        if (qVe.Count() is > 0 and var ve) kq.Add($"{ve} hồ sơ phòng đã lập xong trở về danh sách Hồ sơ đang lập.");
        if (qGiu.Count() is > 0 and var giu) kq.Add($"{giu} hồ sơ đã được phê duyệt vẫn giữ nguyên, chỉ không còn thuộc đợt này.");
        return kq.Count > 0 ? kq : ["Đợt không có hồ sơ nào."];
    }

    private static Ban NopLuuXoa(KhoDb db, DotNopLuu d, NguoiDung nd)
    {
        var (ve, xoa, giu) = NopLuuChia(db, d.Id);
        var truoc = new Ban
        {
            ["ho_so.DotNopLuu"] = new List<Ban> { Chup(db, d) }, ["ho_so_xoa_theo"] = Chup(db, xoa), ["ho_so_tro_ve_dang_lap"] = Chup(db, ve),
            ["ho_so_da_duyet_giu_lai"] = giu.ThuTuMacDinh().Select(h => h.Id).ToList(),
        };
        giu.ExecuteUpdate(s => s.SetProperty(h => h.DotNopLuuId, (long?)null));
        // "xoa" trước "ve": đổi trạng thái xong thì tập đó không còn khớp điều kiện của tập kia
        xoa.ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, HS.HUY_NHAP).SetProperty(h => h.PhongId, (long?)null).SetProperty(h => h.SoQuanLy, (int?)null).SetProperty(h => h.HoSoSo, (int?)null));
        ve.ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, HS.NHAP).SetProperty(h => h.DotNopLuuId, (long?)null)
            .SetProperty(h => h.PhongId, (long?)null).SetProperty(h => h.SoQuanLy, (int?)null).SetProperty(h => h.HoSoSo, (int?)null));
        d.TrangThai = DotNopLuu.CacTrangThai.DA_XOA;
        db.SaveChanges();
        return truoc;
    }

    private static List<string> NhapKhoHeQua(KhoDb db, DotNhapKho d)
    {
        var n = db.HoSo.Count(h => h.DotNhapKhoId == d.Id && h.TrangThai != HS.HUY_NHAP);
        return d.TrangThai == DotNhapKho.CacTrangThai.NHAP ? [$"{n} hồ sơ trong đợt trở về danh sách chờ nhập kho."]
            : [$"{n} hồ sơ vẫn ở trong kho, đúng nơi đặt hiện tại.", "Đợt không còn trong sổ nhập kho M10."];
    }

    private static Ban NhapKhoXoa(KhoDb db, DotNhapKho d, NguoiDung nd)
    {
        var q = db.HoSo.Where(h => h.DotNhapKhoId == d.Id);
        var ids = q.ThuTuMacDinh().Select(h => h.Id).ToList();
        q.ExecuteUpdate(s => s.SetProperty(h => h.DotNhapKhoId, (long?)null));
        var kq = new Ban().Xoa(db, db.DotNhapKho.Where(x => x.Id == d.Id));
        kq["ho_so_trong_dot"] = ids;
        return kq;
    }

    // ---------------- Khai thác, kiểm kê, xét hủy, điều chuyển ----------------

    private static List<string> PhieuHeQua(KhoDb db, PhieuYeuCau p)
    {
        var kq = new List<string>();
        if (db.GiaoNhan.Any(g => g.PhieuId == p.Id)) kq.Add("Dòng giao nhận trong sổ M12 (M14) bị xóa theo.");
        if (db.BienBanHuHong.Count(b => b.GiaoNhan.PhieuId == p.Id) is > 0 and var n) kq.Add($"{n} biên bản hư hỏng, mất (M15) bị xóa theo.");
        return kq;
    }

    private static Ban PhieuXoa(KhoDb db, PhieuYeuCau p, NguoiDung nd)
    {
        var ids = p.DsHoSo.OrderBy(h => h.PhongId is null).ThenBy(h => h.Phong?.So ?? "", ThuTuPython.Chung).ThenBy(h => h.HoSoSo is null).ThenBy(h => h.HoSoSo).ThenBy(h => h.Id).Select(h => h.Id).ToList();
        var kq = new Ban().Xoa(db, db.DongBienBan.Where(x => x.BienBan.GiaoNhan.PhieuId == p.Id)).Xoa(db, db.BienBanHuHong.Where(x => x.GiaoNhan.PhieuId == p.Id)).Xoa(db, db.GiaoNhan.Where(x => x.PhieuId == p.Id));
        kq[NhatKyTuDong.TenBang(typeof(PhieuYeuCau))] = new List<Ban> { Chup(db, p) };
        db.Database.ExecuteSql($"DELETE FROM [dbo].[khai_thac_phieuyeucau_ho_so] WHERE phieuyeucau_id = {p.Id}");
        db.PhieuYeuCau.Where(x => x.Id == p.Id).ExecuteDelete();
        kq["ho_so_cua_phieu"] = ids;
        return kq;
    }

    private static readonly string[] DaCoQuyetDinhHuy = [DotXetHuy.CacTrangThai.DA_QUYET_DINH, DotXetHuy.CacTrangThai.DA_BAN_GIAO];
    private static IQueryable<HoSo> XetHuyChoHuy(KhoDb db, DotXetHuy d) => DaCoQuyetDinhHuy.Contains(d.TrangThai)
        ? db.HoSo.Where(h => h.TrangThai == HS.CHO_HUY && h.DsDongXetHuy.Any(x => x.DotId == d.Id && x.ConTrongDanhMuc)) : db.HoSo.Where(h => false);

    private static List<string> XetHuyHeQua(KhoDb db, DotXetHuy d)
    {
        List<string> kq = [$"Danh mục {db.DongDanhMuc.Count(x => x.DotId == d.Id && x.ConTrongDanhMuc)} hồ sơ, Hội đồng và {db.TepDot.Count(t => t.DotId == d.Id)} bản quét của đợt bị xóa theo."];
        if (XetHuyChoHuy(db, d).Count() is > 0 and var n) kq.Add($"{n} hồ sơ đang chờ tiêu hủy trở lại trạng thái trước khi có quyết định hủy.");
        if (d.TrangThai == DotXetHuy.CacTrangThai.HOAN_TAT)
            kq.Add("Hồ sơ đã tiêu hủy vẫn ghi là đã tiêu hủy. Lưu ý: QĐ 424 Điều 18 khoản 5 yêu cầu giữ hồ sơ về việc hủy ít nhất 20 năm.");
        return kq;
    }

    private static Ban XetHuyXoa(KhoDb db, DotXetHuy d, NguoiDung nd)
    {
        var ids = XetHuyChoHuy(db, d).ThuTuMacDinh().Select(h => h.Id).ToList();
        db.HoSo.Where(h => ids.Contains(h.Id) && (h.HopId != null || h.ViTriId != null)).ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, HS.TRONG_KHO));
        db.HoSo.Where(h => ids.Contains(h.Id) && h.TrangThai == HS.CHO_HUY).ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, HS.DA_NOP_LUU));
        var kq = new Ban().Xoa(db, db.YKienGiuLai.Where(y => y.Dong.DotId == d.Id)).Xoa(db, db.TepDot.Where(t => t.DotId == d.Id))
            .Xoa(db, db.ThanhVienHoiDong.Where(t => t.DotId == d.Id)).Xoa(db, db.DongDanhMuc.Where(x => x.DotId == d.Id)).Xoa(db, db.DotXetHuy.Where(x => x.Id == d.Id));
        kq["ho_so_het_cho_huy"] = ids;
        return kq;
    }

    private static List<string> DieuChuyenHeQua(KhoDb db, DotDieuChuyen d)
    {
        var n = db.DongDieuChuyen.Count(x => x.DotId == d.Id && x.ConTrongDot);
        return [d.TrangThai == DotDieuChuyen.CacTrangThai.DA_DIEU_CHUYEN ? $"{n} hồ sơ đã điều chuyển vẫn ở nơi mới, không tự chuyển ngược lại." : $"Danh sách {n} hồ sơ của đợt bị xóa theo; bản thân hồ sơ không thay đổi."];
    }

    private static Ban ViTriXoa(KhoDb db, ViTri v, NguoiDung nd)
    {
        if (v.Kho is { CoSoDo: true } kho && ChuanHoaJson.Doc(kho.SoDo) is Ban sd && sd.GetValueOrDefault("o") is List<object?> o && o.Exists(x => ((Ban)x!)["ma"] as string == v.Ma))
        {
            sd["o"] = o.Where(x => ((Ban)x!)["ma"] as string != v.Ma).ToList();
            kho.SoDo = ChuanHoaJson.Ghi(sd);
            db.SaveChanges();
        }
        return new Ban().Xoa(db, db.ViTri.Where(x => x.Id == v.Id));
    }

    private static Ban NguoiDungXoa(KhoDb db, NguoiDung u, NguoiDung nd)
    {
        if (u.Id == nd.Id) throw new LoiNghiepVu("Không tự xóa tài khoản của mình.");
        db.PhienDangNhap.Where(p => p.NguoiDungId == u.Id).ExecuteDelete();
        return new Ban().Xoa(db, db.PhanCong.Where(p => p.NguoiDungId == u.Id)).Xoa(db, db.NguoiDung.Where(x => x.Id == u.Id));
    }

    // ---------------- Sổ đăng ký các loại xóa được ----------------

    private static bool GhiDuocKho(KhoDb db, NguoiDung nd, long khoId) => db.ViTriTrongPhamVi(nd, QH.NHAP_KHO).Any(v => v.Id == khoId);
    private static string Hoa(string s) => s.ToUpperInvariant();
    private const string KHO_HE_THONG = "Kho và hệ thống";

    public static readonly Dictionary<string, Loai> LOAI = new()
    {
        ["danh-muc"] = new Loai<BangDanhMuc>
        {
            Ten = "Danh mục hồ sơ", TrangDs = "danh_muc_ds", Xoa = DanhMucXoa, He = DanhMucHeQua, Nhap = b => b.SuaDuoc, Quyen = (db, u, _) => db.CoQuyen(u, "danh_muc.quan_ly"),
            Tim = s => { var h = Hoa(s); return b => b.SoQuyetDinh.ToUpper().Contains(h) || b.TrichYeu.ToUpper().Contains(h); },
        },
        ["ho-so"] = new Loai<HoSo>
        {
            Ten = "Hồ sơ", TrangDs = "ho_so_ds", GiuDuLieu = true, Xoa = HoSoXoa, He = HoSoHeQua, LyDoChan = HoSoChan, ConLai = h => h.TrangThai != HS.HUY_NHAP, PhamVi = (pv, _) => h => pv.Contains(h.DonViId),
            Nhap = h => h.TrangThai == HS.NHAP, Quyen = (db, u, h) => db.CoQuyen(u, QH.LAP, h.DonViId), KemTheo = q => q.Include(h => h.DonVi).Include(h => h.Hop).Include(h => h.ViTri),
            Tim = s => { var h = NghiepVu.TimKiem.ChuBatKy(ChuViet.KhongDau(s).Trim()); return x => x.TimKiem.Contains(h); },
        },
        ["nop-luu"] = new Loai<DotNopLuu>
        {
            Ten = "Đợt nộp lưu", TrangDs = "dot_nop_luu_ds", GiuDuLieu = true, Xoa = NopLuuXoa, He = NopLuuHeQua, ConLai = d => d.TrangThai != DotNopLuu.CacTrangThai.DA_XOA, PhamVi = (pv, _) => d => pv.Contains(d.DonViId),
            Nhap = d => d.SuaDuoc, Quyen = (db, u, d) => db.CoQuyen(u, QH.LAP, d.DonViId), KemTheo = q => q.Include(d => d.DonVi),
            Tim = s => { var h = Hoa(s); return d => d.DonVi.Ten.ToUpper().Contains(h) || d.CanCu.ToUpper().Contains(h); },
        },
        ["nhap-kho"] = new Loai<DotNhapKho>
        {
            Ten = "Đợt nhập kho", TrangDs = "nhap_kho_ds", Xoa = NhapKhoXoa, He = NhapKhoHeQua, Nhap = d => d.TrangThai == DotNhapKho.CacTrangThai.NHAP, Quyen = (db, u, _) => db.CoQuyen(u, QH.TIEP_NHAN),
            PhamVi = (pv, _) => d => d.NguoiBanGiao.DonViId != null && pv.Contains(d.NguoiBanGiao.DonViId.Value) && !d.DsHoSo.Any(h => !pv.Contains(h.DonViId)),
            Tim = s => { var h = Hoa(s); return d => d.NguoiBanGiao.HoTen.ToUpper().Contains(h) || d.GhiChu.ToUpper().Contains(h); },
        },
        ["phieu"] = new Loai<PhieuYeuCau>
        {
            Ten = "Phiếu yêu cầu, mượn trả", TrangDs = "phieu_ds", Xoa = PhieuXoa, He = PhieuHeQua, PhamVi = (pv, _) => p => p.DonViId != null && pv.Contains(p.DonViId.Value), KemTheo = q => q.Include(p => p.DonVi),
            LyDoChan = (_, p) => p.TrangThai == PhieuYeuCau.CacTrangThai.DANG_SU_DUNG && p.CanHoanTra ? "Hồ sơ của phiếu này đang ở ngoài kho. Ghi nhận trả lại trước, để không mất dấu người đang giữ hồ sơ." : null,
            Nhap = p => p.SuaDuoc, Dung = p => p.TrangThai is PhieuYeuCau.CacTrangThai.TU_CHOI or PhieuYeuCau.CacTrangThai.DA_HUY,
            Quyen = (db, u, p) => p.NguoiLapId == u.Id || db.CoQuyen(u, "khai_thac.lap_phieu_thay") || p.KhongDangNhap && db.CoQuyen(u, "khai_thac.giao_nhan"),
            Tim = s => { var h = Hoa(s); return p => p.HoTen.ToUpper().Contains(h) || p.NoiDung.ToUpper().Contains(h); },
        },
        ["kiem-ke"] = new Loai<DotKiemKe>
        {
            Ten = "Đợt kiểm kê", TrangDs = "kiem_ke_ds", PhamVi = (pv, _) => d => d.PhamVi.KhoId == null && d.PhamVi.DonViQuanLyId != null && pv.Contains(d.PhamVi.DonViQuanLyId.Value) || d.PhamVi.Kho!.DonViQuanLyId != null && pv.Contains(d.PhamVi.Kho.DonViQuanLyId.Value),
            Xoa = (db, d, _) => new Ban().Xoa(db, db.DongKiemKe.Where(x => x.HopKiemKe.DotId == d.Id)).Xoa(db, db.HopKiemKe.Where(x => x.DotId == d.Id)).Xoa(db, db.DotKiemKe.Where(x => x.Id == d.Id)),
            He = (db, d) => [$"Kết quả kiểm của {db.HopKiemKe.Count(h => h.DotId == d.Id && h.DaKiem)}/{db.HopKiemKe.Count(h => h.DotId == d.Id)} hộp, tầng bị xóa theo. Hồ sơ trong kho không thay đổi."],
            Nhap = d => d.TrangThai == DotKiemKe.CacTrangThai.DANG_KIEM, Dung = d => d.TrangThai == DotKiemKe.CacTrangThai.DUNG,
            Quyen = (db, u, d) => db.CoQuyen(u, "kiem_ke.thuc_hien") && db.KiemKeTrongPhamVi(u).Any(x => x.Id == d.Id), Tim = s => { var h = Hoa(s); return d => d.Ten.ToUpper().Contains(h); },
        },
        ["dieu-chuyen"] = new Loai<DotDieuChuyen>
        {
            Ten = "Đợt điều chuyển", TrangDs = "dieu_chuyen_ds", He = DieuChuyenHeQua, PhamVi = (pv, _) => d => d.TuDonViId != null && pv.Contains(d.TuDonViId.Value) || d.TuDonViId == null && d.TuHop != null && pv.Contains(d.TuHop.DonViId),
            Xoa = (db, d, _) => new Ban().Xoa(db, db.DongDieuChuyen.Where(x => x.DotId == d.Id)).Xoa(db, db.DotDieuChuyen.Where(x => x.Id == d.Id)),
            Nhap = d => d.TrangThai == DotDieuChuyen.CacTrangThai.NHAP, Dung = d => d.TrangThai == DotDieuChuyen.CacTrangThai.HUY,
            Quyen = (db, u, d) => db.CoQuyen(u, "dieu_chuyen.lap") && db.DieuChuyenTrongPhamVi(u).Any(x => x.Id == d.Id), Tim = s => { var h = Hoa(s); return d => d.CanCu.ToUpper().Contains(h); },
            KemTheo = q => q.Include(d => d.TuDonVi).Include(d => d.DenDonVi).Include(d => d.TuHop).Include(d => d.DenHop),
        },
        ["xet-huy"] = new Loai<DotXetHuy>
        {
            Ten = "Đợt xét hủy", TrangDs = "dot_xet_huy_ds", Xoa = XetHuyXoa, He = XetHuyHeQua, PhamVi = (pv, _) => d => d.ChiNhanhId != null && pv.Contains(d.ChiNhanhId.Value),
            Nhap = d => d.TrangThai == DotXetHuy.CacTrangThai.LAP_DANH_MUC, Dung = d => d.TrangThai == DotXetHuy.CacTrangThai.DUNG,
            Quyen = (db, u, d) => db.CoQuyen(u, "xet_huy.lap") && db.XetHuyTrongPhamVi(u).Any(x => x.Id == d.Id), Tim = s => { var h = Hoa(s); return d => d.Ten.ToUpper().Contains(h); },
        },
        ["so-ra-vao"] = new Loai<SoRaVaoKho>
        {
            Ten = "Sổ ra vào kho (M09)", TrangDs = "so_ra_vao", Xoa = (db, o, _) => new Ban().Xoa(db, db.SoRaVaoKho.Where(x => x.Id == o.Id)), KemTheo = q => q.Include(o => o.Kho),
            PhamVi = (pv, _) => o => o.Kho.KhoId == null && o.Kho.DonViQuanLyId != null && pv.Contains(o.Kho.DonViQuanLyId.Value) || o.Kho.Kho!.DonViQuanLyId != null && pv.Contains(o.Kho.Kho.DonViQuanLyId.Value),
            Nhap = o => o.TrangThai != SoRaVaoKho.CacTrangThai.DA_DUYET, Quyen = (db, u, o) => GhiDuocKho(db, u, o.KhoId),
            Tim = s => { var h = Hoa(s); return o => o.HoTen.ToUpper().Contains(h) || o.MucDich.ToUpper().Contains(h); },
        },
        ["so-chia-khoa"] = new Loai<SoBanGiaoChiaKhoa>
        {
            Ten = "Sổ chìa khóa (M11)", TrangDs = "so_chia_khoa", Xoa = (db, o, _) => new Ban().Xoa(db, db.SoBanGiaoChiaKhoa.Where(x => x.Id == o.Id)), KemTheo = q => q.Include(o => o.Kho),
            PhamVi = (pv, _) => o => o.Kho.KhoId == null && o.Kho.DonViQuanLyId != null && pv.Contains(o.Kho.DonViQuanLyId.Value) || o.Kho.Kho!.DonViQuanLyId != null && pv.Contains(o.Kho.Kho.DonViQuanLyId.Value),
            Nhap = o => o.NguoiNhanId is not null && o.ThoiDiemXacNhan is null, Quyen = (db, u, o) => GhiDuocKho(db, u, o.KhoId),
            Tim = s => { var h = Hoa(s); return o => o.LyDo.ToUpper().Contains(h) || o.NguoiQuanLyKho.ToUpper().Contains(h); },
        },
        ["hop"] = new Loai<Hop>
        {
            Ten = "Hộp, cặp, bìa", TrangDs = "hop_ds", Nhom = KHO_HE_THONG, PhamVi = (pv, _) => h => pv.Contains(h.DonViId), KemTheo = q => q.Include(h => h.ViTri),
            Xoa = (db, h, _) => new Ban().Xoa(db, db.DiChuyenHop.Where(x => x.HopId == h.Id)).Xoa(db, db.Hop.Where(x => x.Id == h.Id)), He = (_, _) => ["Lịch sử di chuyển của hộp bị xóa theo."],
            LyDoChan = (db, h) => ChanThamChieu<Hop>(db, h.Id, "chuyển hộp sang ngừng sử dụng"), Tim = s => { var h = Hoa(s); return x => x.Ma.ToUpper().Contains(h); },
        },
        ["vi-tri"] = new Loai<ViTri>
        {
            Ten = "Vị trí kho", TrangDs = "kho_ds", Nhom = KHO_HE_THONG, Xoa = ViTriXoa, He = (_, _) => ["Ô của vị trí này trên sơ đồ kho (nếu có) cũng được bỏ."], KemTheo = q => q.Include(v => v.Kho),
            PhamVi = (pv, _) => v => v.KhoId == null && v.DonViQuanLyId != null && pv.Contains(v.DonViQuanLyId.Value) || v.Kho!.DonViQuanLyId != null && pv.Contains(v.Kho.DonViQuanLyId.Value),
            LyDoChan = (db, v) => ChanThamChieu<ViTri>(db, v.Id, "chuyển vị trí sang ngừng sử dụng"), Tim = s => { var h = Hoa(s); return x => x.Ma.ToUpper().Contains(h) || x.Ten.ToUpper().Contains(h); },
        },
        ["phong"] = new Loai<Phong>
        {
            Ten = "Phông lưu trữ", TrangDs = "phong_ds", Nhom = KHO_HE_THONG, Xoa = (db, o, _) => new Ban().Xoa(db, db.Phong.Where(x => x.Id == o.Id)), PhamVi = (pv, _) => p => p.DonViId != null && pv.Contains(p.DonViId.Value),
            LyDoChan = (db, p) => ChanThamChieu<Phong>(db, p.Id, "chuyển phông sang ngừng sử dụng"), Tim = s => { var h = Hoa(s); return x => x.So.ToUpper().Contains(h) || x.Ten.ToUpper().Contains(h); },
        },
        ["don-vi"] = new Loai<DonVi>
        {
            Ten = "Đơn vị", TrangDs = "don_vi_ds", Nhom = KHO_HE_THONG, Xoa = (db, o, _) => new Ban().Xoa(db, db.DonVi.Where(x => x.Id == o.Id)), PhamVi = (pv, _) => d => pv.Contains(d.Id),
            LyDoChan = (db, d) => ChanThamChieu<DonVi>(db, d.Id, "chuyển đơn vị sang ngừng hoạt động"), Tim = s => { var h = Hoa(s); return x => x.Ma.ToUpper().Contains(h) || x.Ten.ToUpper().Contains(h); },
        },
        ["nguoi-dung"] = new Loai<NguoiDung>
        {
            Ten = "Người dùng", TrangDs = "nguoi_dung_ds", Nhom = KHO_HE_THONG, Xoa = NguoiDungXoa, He = (_, _) => ["Các phân công vai trò của tài khoản bị xóa theo."], KemTheo = q => q.Include(u => u.DonVi),
            PhamVi = (pv, _) => u => u.DonViId != null && pv.Contains(u.DonViId.Value), LyDoChan = (db, u) => ChanThamChieu<NguoiDung>(db, u.Id, "khóa tài khoản thay cho xóa"),
            Tim = s => { var h = Hoa(s); return x => x.Username.ToUpper().Contains(h) || x.HoTen.ToUpper().Contains(h); },
        },
    };

    private static readonly Dictionary<Type, string> TheoBang = LOAI.ToDictionary(x => x.Value.Bang, x => x.Key);

    /// <summary>Mã loại của một dòng dữ liệu; null nếu loại đó không xóa được.</summary>
    public static string? MaLoai(object? o)
    {
        for (var t = o?.GetType(); t is not null; t = t.BaseType) if (TheoBang.TryGetValue(t, out var ma)) return ma;
        return null;
    }

    /// <summary>Đã đánh dấu xóa từ trước (hồ sơ, đợt nộp lưu).</summary>
    public static bool DaXoa(object o) => o is HoSo { TrangThai: HS.HUY_NHAP } or DotNopLuu { TrangThai: DotNopLuu.CacTrangThai.DA_XOA };

    /// <summary>Dữ liệu người dùng được xóa với quyền quản trị (rỗng nếu không có quyền).</summary>
    public static IQueryable<IThucThe> TrongPhamViQuanTri(KhoDb db, NguoiDung nd, Loai lx, string tim = "", IReadOnlyCollection<long>? ids = null) => lx.Con(db, db.PhamVi(nd, XOA_TAT_CA), tim, ids);

    /// <summary>Người dùng có được xóa dòng này không: quản trị trong phạm vi, hoặc người lập khi còn là bản nháp.</summary>
    public static bool DuocXoa(KhoDb db, NguoiDung? nd, Loai lx, IThucThe o)
    {
        if (nd is null) return false;
        if (lx.ChuaDuyet(o) && lx.QuyenNhap(db, nd, o)) return true;
        return db.CoQuyen(nd, XOA_TAT_CA) && (db.PhamVi(nd, XOA_TAT_CA) is null || TrongPhamViQuanTri(db, nd, lx, ids: [Id(o)]).Any());
    }

    public static long Id(IThucThe o) => (long)GiaoDien.GiaTri.Lay(o, "pk", out _)!;

    public static string TrangThaiChu(object o) => o switch
    {
        BangDanhMuc x => x.TrangThaiHienThi, HoSo x => x.TrangThaiHienThi, DotNopLuu x => x.TrangThaiHienThi, DotNhapKho x => x.TrangThaiHienThi, PhieuYeuCau x => x.TrangThaiHienThi,
        DotKiemKe x => x.TrangThaiHienThi, DotDieuChuyen x => x.TrangThaiHienThi, DotXetHuy x => x.TrangThaiHienThi, SoRaVaoKho x => x.TrangThaiHienThi,
        SoBanGiaoChiaKhoa x => x.ThoiDiemXacNhan is not null ? "Đã xác nhận" : x.NguoiNhanId is not null ? "Chờ xác nhận" : "Đã ghi sổ",
        Hop { ConSuDung: true } or ViTri { ConSuDung: true } or Phong { ConSuDung: true } => "Đang sử dụng",
        Hop or ViTri or Phong => "Ngừng sử dụng",
        DonVi x => x.ConHieuLuc ? "Hoạt động" : "Ngừng hoạt động",
        NguoiDung x => x.IsActive ? "Hoạt động" : "Đã khóa",
        _ => "",
    };

    public static string TenHienThi(object o) => o switch
    {
        HoSo h => $"{(h.Ma.Length > 0 ? h.Ma : "(chưa có mã)")} · {h.TieuDe}",
        SoRaVaoKho x => string.Create(CultureInfo.InvariantCulture, $"{x.Kho.Ma} {x.Ngay:dd'/'MM'/'yyyy} {x.GioVao:HH':'mm} · {x.HoTen}: {x.MucDich}"),
        SoBanGiaoChiaKhoa x => $"{x.Kho.Ma} · {x.LoaiHienThi}: {x.LyDo}",
        PhieuYeuCau p => $"{p} · {p.HoTen}",
        ViTri v => $"{v.Ma} · {v.Ten}",
        _ => o.ToString()!,
    };

    [GeneratedRegex(@"table ""[^""]*?\.?(\w+)""")] private static partial Regex BangTrongLoi();

    /// <summary>Xóa một hoặc nhiều dòng cùng loại. Một dòng không xóa được thì không xóa dòng nào.</summary>
    public static int Xoa(KhoDb db, string maLoai, IReadOnlyCollection<long> ids, NguoiDung nd, string lyDo) => db.TronVen(() =>
    {
        var lx = LOAI[maLoai];
        lyDo = lyDo.Trim();
        if (lyDo.Length > 500) lyDo = lyDo[..500];
        var ds = lx.Khoa(db, ids).Where(o => !DaXoa(o)).ToList();
        if (ds.Count != ids.Count) throw new LoiNghiepVu("Dữ liệu đã được xóa hoặc không còn tồn tại. Tải lại danh sách.");
        foreach (var o in ds)
        {
            var ten = TenHienThi(o);
            if (!DuocXoa(db, nd, lx, o)) throw new LoiNghiepVu($"{ten}: đã được phê duyệt hoặc ngoài phạm vi của bạn, chỉ quản trị xóa được.");
            if (!lx.ChuaDuyet(o) && lyDo == "") throw new LoiNghiepVu("Ghi lý do xóa.");
            if (lx.Chan(db, o) is { } loi) throw new LoiNghiepVu($"{ten}: {loi}");
            var (id, tt, nhap) = (Id(o), TrangThaiChu(o), lx.LaNhap(o));
            Ban truoc;
            try { truoc = ChoPhepXoa(db, () => lx.ThucHien(db, o, nd)); }
            catch (Exception e) when ((e as SqlException ?? e.InnerException as SqlException) is { Number: 547 } s)
            {
                var bang = BangTrongLoi().Match(s.Message) is { Success: true } m ? db.Model.GetEntityTypes().FirstOrDefault(t => t.GetTableName() == m.Groups[1].Value)?.ClrType : null;
                throw new LoiNghiepVu($"{ten}: còn dữ liệu gắn với mục này ({(bang is null ? "dữ liệu khác" : GiaoDien.TruongDuLieu.TenBang(bang))}).");
            }
            db.Ghi(NhatKyHeThong.CacHanhDong.XOA, nd, doiTuong: NhatKyTuDong.TenBang(lx.Bang), doiTuongId: id,
                moTa: $"Xóa {(nhap ? "bản nháp " : "")}{lx.Ten.ToLowerInvariant()}: {ten}" + (tt != "" ? $" ({tt})" : "") + (lyDo != "" ? $". Lý do: {lyDo}" : ""), truoc: truoc);
        }
        return ds.Count;
    });
}
