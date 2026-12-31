using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;
using L = KhoHstl.DuLieu.DotDieuChuyen.CacLoai;
using TT = KhoHstl.DuLieu.DotDieuChuyen.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Điều chuyển hồ sơ (chi nhánh xác nhận 02/12/2026; QĐ 424 Đ35–37 cho trường hợp tổ chức lại). Cán bộ lưu trữ lập đợt, chọn hồ sơ, gửi;
/// Lãnh đạo lưu trữ (khác người lập) xác nhận thì hồ sơ sang đơn vị nhận, sang hộp đích, hoặc thành "đã chuyển ra kho, chi nhánh khác".
/// Hồ sơ đang cho mượn phải nhận lại trước khi chuyển hộp hoặc chuyển ra ngoài. Không sửa sau khi đã điều chuyển.
/// </summary>
public static class DieuChuyen
{
    public const string LAP = "dieu_chuyen.lap", XAC_NHAN = "dieu_chuyen.xac_nhan";
    private static readonly Dictionary<string, string[]> DUOC_CHUYEN = new() { [L.DON_VI] = [HS.DA_NOP_LUU, HS.TRONG_KHO, HS.CHO_HUY], [L.HOP] = [HS.TRONG_KHO], [L.NGOAI] = [HS.DA_NOP_LUU, HS.TRONG_KHO] };

    private static DotDieuChuyen Khoa(KhoDb db, long id) => db.KhoaMot<DotDieuChuyen>(id)!;
    private static void DangLap(DotDieuChuyen d) { if (d.TrangThai != TT.NHAP) throw new LoiNghiepVu("Đợt không ở trạng thái đang lập."); }
    private static string Nam(IEnumerable<object> ds) => string.Join("; ", ds.Take(5));

    public static IQueryable<HoSo> UngVien(KhoDb db, DotDieuChuyen dot)
    {
        var (tt, hop, dv) = (DUOC_CHUYEN[dot.Loai], dot.TuHopId, dot.TuDonViId);
        var q = db.HoSo.Where(h => tt.Contains(h.TrangThai));
        q = dot.Loai == L.HOP ? q.Where(h => h.HopId == hop) : q.Where(h => h.DonViId == dv);
        var dang = db.HoSo.DangDieuChuyen().Select(h => h.Id);
        return q.Where(h => !dang.Contains(h.Id));
    }

    /// <summary>ds = null: mọi hồ sơ chuyển được.</summary>
    public static int ThemHoSo(KhoDb db, long id, List<long>? ids) => db.TronVen(() =>
    {
        var dot = Khoa(db, id);
        DangLap(dot);
        var ds = (ids is null ? UngVien(db, dot) : db.HoSo.Where(h => ids.Contains(h.Id))).ThuTuMacDinh().ToList();
        if (ds.Count == 0) throw new LoiNghiepVu("Chọn ít nhất một hồ sơ.");
        if (ids is not null)
        {
            var hopLe = UngVien(db, dot).Where(h => ids.Contains(h.Id)).Select(h => h.Id).ToHashSet();
            if (ds.FindAll(h => !hopLe.Contains(h.Id)) is { Count: > 0 } sai)
                throw new LoiNghiepVu("Hồ sơ không thuộc đơn vị/hộp nguồn, không ở trạng thái được chuyển hoặc đang trong đợt khác: " + Nam(sai));
        }
        db.ThemHangLoat(ds.Select(h => new DongDieuChuyen { DotId = id, HoSoId = h.Id, DonViCuId = h.DonViId, HopCuId = h.HopId, TrangThaiCu = h.TrangThai }));
        return ds.Count;
    });

    public static void BoRa(KhoDb db, long id, long dongId) => db.TronVen(() =>
    {
        DangLap(Khoa(db, id));
        var d = db.DongDieuChuyen.FirstOrDefault(x => x.DotId == id && x.Id == dongId && x.ConTrongDot) ?? throw new LoiNghiepVu("Hồ sơ không còn trong đợt.");
        d.ConTrongDot = false;
        db.SaveChanges();
    });

    public static void Gui(KhoDb db, long id) => db.TronVen(() =>
    {
        var dot = Khoa(db, id);
        DangLap(dot);
        if (!db.DongDieuChuyen.Any(d => d.DotId == id && d.ConTrongDot)) throw new LoiNghiepVu("Đợt chưa có hồ sơ.");
        (dot.TrangThai, dot.LyDo) = (TT.CHO_XAC_NHAN, "");
        db.SaveChanges();
    });

    public static void XacNhan(KhoDb db, long id, NguoiDung nd, bool dongY, string lyDo) => db.TronVen(() =>
    {
        var dot = Khoa(db, id);
        if (dot.TrangThai != TT.CHO_XAC_NHAN) throw new LoiNghiepVu("Đợt không ở trạng thái chờ xác nhận.");
        if (nd.Id == dot.NguoiLapId) throw new LoiNghiepVu("Người lập không tự xác nhận.");
        if (!dongY)
        {
            if (lyDo.Trim() == "") throw new LoiNghiepVu("Ghi lý do trả lại.");
            (dot.TrangThai, dot.LyDo) = (TT.NHAP, lyDo.Trim());
            db.SaveChanges();
            return;
        }
        var ids = db.DongDieuChuyen.Where(d => d.DotId == id && d.ConTrongDot).Select(d => d.HoSoId).ToList();
        db.KhoaDong<HoSo>(ids);
        var ds = db.HoSo.Where(h => ids.Contains(h.Id)).ThuTuMacDinh().ToList();
        var duoc = DUOC_CHUYEN[dot.Loai];
        if (ds.FindAll(h => (dot.Loai == L.HOP ? h.HopId != dot.TuHopId : h.DonViId != dot.TuDonViId) || !duoc.Contains(h.TrangThai)) is { Count: > 0 } sai)
            throw new LoiNghiepVu("Hồ sơ đã thay đổi từ lúc lập đợt: " + Nam(sai));
        if (dot.Loai is L.HOP or L.NGOAI && db.HoSo.DangSuDung().Where(h => ids.Contains(h.Id)).ThuTuMacDinh().Take(5).ToList() is { Count: > 0 } muon)
            throw new LoiNghiepVu("Hồ sơ đang cho mượn, phải nhận lại trước: " + Nam(muon));
        if (dot.Loai == L.DON_VI)
        {
            var ma = ds.Where(h => h.Ma != "").Select(h => h.Ma.ToLowerInvariant()).ToHashSet();
            var trung = db.HoSo.Where(h => h.DonViId == dot.DenDonViId && h.TrangThai != HS.HUY_NHAP && h.Ma != "").ThuTuMacDinh().Select(h => h.Ma).ToList().FindAll(m => ma.Contains(m.ToLowerInvariant()));
            if (trung.Count > 0) throw new LoiNghiepVu("Đơn vị nhận đã có hồ sơ cùng mã: " + Nam(trung) + ". Sửa mã trước khi điều chuyển.");
        }
        else if (dot.Loai == L.HOP && !db.KhoaMot<Hop>(dot.DenHopId!.Value)!.ConSuDung) throw new LoiNghiepVu("Hộp đích đã ngừng sử dụng.");
        foreach (var h in ds)
        {
            if (dot.Loai == L.DON_VI) h.DonViId = dot.DenDonViId!.Value;
            else if (dot.Loai == L.HOP) h.HopId = dot.DenHopId;
            else h.TrangThai = HS.DA_CHUYEN_DI;
        }
        db.SaveChanges();
        (dot.TrangThai, dot.NguoiXacNhanId, dot.ThoiDiemXacNhan) = (TT.DA_DIEU_CHUYEN, nd.Id, Gio.BayGio());
        db.SaveChanges();
    });

    public static void Huy(KhoDb db, long id, string lyDo) => db.TronVen(() =>
    {
        var dot = Khoa(db, id);
        if (dot.TrangThai is not (TT.NHAP or TT.CHO_XAC_NHAN)) throw new LoiNghiepVu("Đợt đã điều chuyển, không hủy được.");
        if (lyDo.Trim() == "") throw new LoiNghiepVu("Ghi lý do hủy.");
        (dot.TrangThai, dot.LyDo) = (TT.HUY, lyDo.Trim());
        db.SaveChanges();
    });
}
