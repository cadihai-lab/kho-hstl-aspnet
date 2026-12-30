using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>Mã quyền về hồ sơ.</summary>
public static class QH
{
    public const string XEM_DON_VI = "ho_so.xem_don_vi";
    public const string XEM_TAT_CA = "ho_so.xem_tat_ca";
    public const string LAP = "ho_so.lap_nop_luu";
    public const string TIEP_NHAN = "ho_so.tiep_nhan";
    public const string KIEM_SOAT = "ho_so.kiem_soat_nop_luu";
    public const string DUYET = "ho_so.duyet_nop_luu";
    public const string DE_XUAT_XOA = "ho_so.de_xuat_xoa";
    public const string DUYET_XOA = "ho_so.duyet_xoa";
    public const string DU_LIEU_CU = "ho_so.nhap_du_lieu_cu";
    public const string NHAP_KHO = "kho.nhap_kho";
    internal static readonly string[] XEM = [XEM_TAT_CA, XEM_DON_VI, LAP, TIEP_NHAN, KIEM_SOAT, DUYET, DE_XUAT_XOA, DUYET_XOA];
}

/// <summary>Ai xem được hồ sơ, đợt nộp lưu nào; và hồ sơ nào đang vướng việc khác.</summary>
public static class XemHoSo
{
    /// <summary>null: toàn chi nhánh. Phòng ban xem hồ sơ của phòng mình theo đơn vị của tài khoản (chi nhánh xác nhận 02/12/2026).</summary>
    public static HashSet<long>? PhamViXem(this KhoDb db, NguoiDung nd)
    {
        if (db.PhamViHopNhat(nd, QH.XEM) is not { } pv) return null;
        if (nd.DonViId is { } dv) pv.Add(dv);
        return pv;
    }

    public static bool CoTheXem(this KhoDb db, NguoiDung nd) => nd.DonViId is not null || QH.XEM.Any(m => db.CoQuyen(nd, m));

    public static IQueryable<HoSo> HoSoTrongPhamVi(this KhoDb db, NguoiDung nd)
    {
        var q = db.HoSo.Where(h => h.TrangThai != TT.HUY_NHAP);
        return db.PhamViXem(nd) is { } pv ? q.Where(h => pv.Contains(h.DonViId)) : q;
    }

    public static IQueryable<DotNopLuu> DotTrongPhamVi(this KhoDb db, NguoiDung nd)
    {
        var q = db.DotNopLuu.Where(d => d.TrangThai != DotNopLuu.CacTrangThai.DA_XOA);
        return db.PhamViXem(nd) is { } pv ? q.Where(d => pv.Contains(d.DonViId)) : q;
    }

    /// <summary>Bỏ các đợt đã gửi mà mọi hồ sơ trong đó đã bị hủy hoặc xóa. Đợt phòng đang lập vẫn giữ dù chưa có hồ sơ.</summary>
    public static IQueryable<DotNopLuu> ConHoSo(this IQueryable<DotNopLuu> q) =>
        q.Where(d => d.TrangThai == DotNopLuu.CacTrangThai.NHAP || d.DsHoSo.Any(h => h.TrangThai != TT.HUY_NHAP));

    public static readonly string[] O_TRONG_KHO = [TT.TRONG_KHO, TT.CHO_HUY];
    public static IQueryable<HoSo> DangOTrongKho(this IQueryable<HoSo> q) => q.Where(h => O_TRONG_KHO.Contains(h.TrangThai));

    private static readonly string[] CanTra = [PhieuYeuCau.CacHinhThuc.TAI_CHO, PhieuYeuCau.CacHinhThuc.MANG_RA];
    /// <summary>Đang ở ngoài kho theo một phiếu chưa hoàn trả.</summary>
    public static IQueryable<HoSo> DangSuDung(this IQueryable<HoSo> q) =>
        q.Where(h => h.DsPhieuKhaiThac.Any(p => p.TrangThai == PhieuYeuCau.CacTrangThai.DANG_SU_DUNG && CanTra.Contains(p.HinhThuc)));

    private static readonly string[] DotChuyenMo = [DotDieuChuyen.CacTrangThai.NHAP, DotDieuChuyen.CacTrangThai.CHO_XAC_NHAN];
    /// <summary>Đang trong một đợt điều chuyển chưa xong.</summary>
    public static IQueryable<HoSo> DangDieuChuyen(this IQueryable<HoSo> q) =>
        q.Where(h => h.DsDieuChuyen.Any(d => d.ConTrongDot && DotChuyenMo.Contains(d.Dot.TrangThai)));

    private static readonly string[] DotHuyMo = [DotXetHuy.CacTrangThai.LAP_DANH_MUC, DotXetHuy.CacTrangThai.HOI_DONG, DotXetHuy.CacTrangThai.DA_HOP,
        DotXetHuy.CacTrangThai.DA_QUYET_DINH, DotXetHuy.CacTrangThai.DA_BAN_GIAO];
    /// <summary>Đang nằm trong danh mục của một đợt xét hủy chưa kết thúc.</summary>
    public static IQueryable<HoSo> DangXetHuy(this IQueryable<HoSo> q) =>
        q.Where(h => h.DsDongXetHuy.Any(d => d.ConTrongDanhMuc && DotHuyMo.Contains(d.Dot.TrangThai)));

    /// <summary>Tên chi nhánh ghi ở đầu mẫu in: đơn vị cấp cao nhất.</summary>
    public static string TenChiNhanh(this KhoDb db) => DonVi.TenInMau(db.DonVi.Where(d => d.DonViChaId == null).OrderBy(d => d.Id).Select(d => d.Ten).FirstOrDefault());

    /// <summary>Điền "Từ hồ sơ số… đến hồ sơ số…" của nhãn M08 theo hồ sơ đang ở trong hộp.</summary>
    public static void CapNhatTuDen(this KhoDb db, long hopId)
    {
        var q = db.HoSo.Where(h => h.HopId == hopId && h.TrangThai == TT.TRONG_KHO);
        var (tu, den) = (q.Min(h => h.HoSoSo), q.Max(h => h.HoSoSo));
        string Chu(int? n) => n is null or 0 ? "" : n.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var (a, b) = (Chu(tu), Chu(den));
        db.Hop.Where(h => h.Id == hopId).ExecuteUpdate(s => s.SetProperty(h => h.TuHoSo, a).SetProperty(h => h.DenHoSo, b));
    }
}

/// <summary>Các đợt nghiệp vụ mà một người được xem, theo đơn vị trong phạm vi được giao.</summary>
public static class XemDot
{
    /// <summary>Kho do đơn vị nào quản lý thì đợt thuộc chi nhánh đó. Kho chưa gán đơn vị quản lý chỉ hiện với người xem toàn chi nhánh.</summary>
    public static IQueryable<DotKiemKe> KiemKeTrongPhamVi(this KhoDb db, NguoiDung nd) =>
        db.PhamViHopNhat(nd, "kiem_ke.xem", "kiem_ke.thuc_hien") is { } pv ? db.DotKiemKe.ThuocDonVi(pv) : db.DotKiemKe;

    public static IQueryable<DotKiemKe> ThuocDonVi(this IQueryable<DotKiemKe> q, HashSet<long> pv) => q.Where(d =>
        d.PhamVi.KhoId == null && d.PhamVi.DonViQuanLyId != null && pv.Contains(d.PhamVi.DonViQuanLyId.Value) || d.PhamVi.Kho!.DonViQuanLyId != null && pv.Contains(d.PhamVi.Kho.DonViQuanLyId.Value));

    /// <summary>Đợt có đơn vị (hoặc hộp) nguồn nằm trong phạm vi người dùng; mỗi chi nhánh chỉ thấy đợt của mình.</summary>
    public static IQueryable<DotDieuChuyen> DieuChuyenTrongPhamVi(this KhoDb db, NguoiDung nd) =>
        db.PhamViHopNhat(nd, "dieu_chuyen.lap", "dieu_chuyen.xac_nhan", XoaDuLieu.XOA_TAT_CA) is { } pv ? db.DotDieuChuyen.ThuocDonVi(pv) : db.DotDieuChuyen;

    public static IQueryable<DotDieuChuyen> ThuocDonVi(this IQueryable<DotDieuChuyen> q, HashSet<long> pv) => q.Where(d =>
        d.TuDonViId != null && pv.Contains(d.TuDonViId.Value) || d.TuDonViId == null && d.TuHop != null && pv.Contains(d.TuHop.DonViId));

    /// <summary>Đợt cũ chưa gán chi nhánh chỉ hiện với người xem toàn chi nhánh.</summary>
    public static IQueryable<DotXetHuy> XetHuyTrongPhamVi(this KhoDb db, NguoiDung nd) =>
        db.PhamViHopNhat(nd, "xet_huy.lap", "xet_huy.thuc_hien", "xet_huy.xem") is { } pv ? db.DotXetHuy.Where(d => d.ChiNhanhId != null && pv.Contains(d.ChiNhanhId.Value)) : db.DotXetHuy;
}

public static class HoSoDangLap
{
    /// <summary>Hồ sơ phòng đang lập, chưa vào đợt nộp lưu nào.</summary>
    public static IQueryable<HoSo> DangLap(this IQueryable<HoSo> q) => q.Where(h => h.TrangThai == HoSo.CacTrangThai.NHAP && h.DotNopLuuId == null);
}
