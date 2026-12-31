using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;
using LD = KhoHstl.DuLieu.DongDanhMuc.CacLyDo;
using LT = KhoHstl.DuLieu.TepDot.CacLoai;
using TT = KhoHstl.DuLieu.DotXetHuy.CacTrangThai;
using VT = KhoHstl.DuLieu.ThanhVienHoiDong.CacVaiTro;

namespace KhoHstl.NghiepVu;

/// <summary>Quyền xét hủy tài liệu.</summary>
public static class QX { public const string LAP = "xet_huy.lap", THUC_HIEN = "xet_huy.thuc_hien", XEM = "xet_huy.xem"; }

/// <summary>
/// Nghiệp vụ xét hủy tài liệu (QT 2719 Điều 13; QĐ 424 Điều 9, 17, 18). Chi nhánh xác nhận ngày 02/12/2026:
/// 1. Hồ sơ kết thúc năm Y, thời hạn N năm: vào danh sách hết hạn từ năm Y + N + HO_SO_HET_HAN_CONG_THEM_NAM.
/// 2. Mỗi đợt có ô "thuộc đối tượng thẩm định"; có đánh dấu thì phải có văn bản thẩm định trước khi ghi quyết định.
/// 3. M18, M19 ký tay rồi tải bản quét; số, ngày quyết định do người dùng nhập. Thành viên Hội đồng gắn tài khoản (chi nhánh yêu cầu
///    22/12/2026) để tự xem danh mục, cho ý kiến; hệ thống tổng hợp theo đa số vào M18. Chưa có tài khoản thì lưu trữ ghi theo phiếu giấy.
/// 4. Hồ sơ vĩnh viễn không bao giờ được hủy; hồ sơ không tự xác định được hạn thì thêm tay, bắt buộc giải trình; trùng lặp cũng vậy.
/// 5. Vẫn cho mượn trong lúc Hội đồng xem xét; từ khi có quyết định hủy thì khóa. Hồ sơ đã hủy không bị xóa.
/// </summary>
public static class XetHuy
{
    public static readonly string[] DUOC_XET = [HS.TRONG_KHO, HS.DA_NOP_LUU];
    private const int SO_THANH_VIEN_TOI_THIEU = 5; // QĐ 424 Đ17 k3

    private static DotXetHuy Khoa(KhoDb db, long id) => db.KhoaMot<DotXetHuy>(id)!;
    private static IQueryable<DongDanhMuc> DongHieuLuc(this KhoDb db, long dotId) => db.DongDanhMuc.Where(d => d.DotId == dotId && d.ConTrongDanhMuc);
    private static List<ThanhVienHoiDong> ThanhVien(KhoDb db, long dotId) => db.ThanhVienHoiDong.Where(t => t.DotId == dotId && t.ConHieuLuc).ThuTuMacDinh().ToList();
    private static string Nam<T>(IEnumerable<T> ds) => string.Join("; ", ds.Take(5));

    /// <summary>Hồ sơ hệ thống tự xác định được là đã hết thời hạn bảo quản tính đến năm `nam`.</summary>
    public static IQueryable<HoSo> HetHan(KhoDb db, int? nam = null)
    {
        var moc = (nam ?? Gio.HomNay().Year) - db.CauHinhChung.HO_SO_HET_HAN_CONG_THEM_NAM;
        return db.HoSo.Where(h => DUOC_XET.Contains(h.TrangThai) && h.ThoiHanLoai == "SO_NAM" && h.CanRaSoat == "" && h.NamKetThuc + h.ThoiHanSoNam <= moc);
    }

    /// <summary>Hồ sơ có thời hạn nhưng hệ thống không tự tính được năm hết hạn: cần lưu trữ xem xét, thêm tay.</summary>
    public static Dictionary<string, IQueryable<HoSo>> KhongTuXacDinh(KhoDb db)
    {
        var q = db.HoSo.Where(h => DUOC_XET.Contains(h.TrangThai));
        return new()
        {
            ["khac"] = q.Where(h => h.ThoiHanLoai == "KHAC"), ["chua_ro_nam"] = q.Where(h => h.ThoiHanLoai == "SO_NAM" && h.NamKetThuc == null),
            ["can_ra_soat"] = q.Where(h => h.ThoiHanLoai == "SO_NAM" && h.NamKetThuc != null && h.CanRaSoat != ""),
        };
    }

    /// <summary>Thêm hồ sơ vào danh mục M16. Trả về số dòng đã thêm.</summary>
    public static int ThemHoSo(KhoDb db, long dotId, NguoiDung nd, List<long> chon, string lyDo, string giaiTrinh) => db.TronVen(() =>
    {
        var dot = Khoa(db, dotId);
        if (dot.TrangThai != TT.LAP_DANH_MUC) throw new LoiNghiepVu("Danh mục đã trình Hội đồng, không thêm được.");
        if (!LD.TatCa.Co(lyDo)) throw new LoiNghiepVu("Chọn lý do hủy.");
        giaiTrinh = giaiTrinh.Trim();
        var ds = db.KhoaDong<HoSo>(chon);
        if (ds.Count == 0) throw new LoiNghiepVu("Chọn ít nhất một hồ sơ.");
        var ids = ds.ConvertAll(h => h.Id);
        var cuaChiNhanh = dot.ChiNhanh?.DsIdCuaChiNhanh(db);
        var hetHan = HetHan(db, dot.NamXet).Where(h => ids.Contains(h.Id)).Select(h => h.Id).ToHashSet();
        var dangXet = db.HoSo.DangXetHuy().Where(h => ids.Contains(h.Id)).Select(h => h.Id).ToHashSet();
        var loi = new List<string>();
        foreach (var h in ds)
        {
            var l = h.ThoiHanLoai == "VINH_VIEN" ? "thời hạn vĩnh viễn, không được hủy"
                : !DUOC_XET.Contains(h.TrangThai) ? $"trạng thái {h.TrangThaiHienThi}"
                : dangXet.Contains(h.Id) ? "đã có trong một đợt xét hủy chưa kết thúc"
                : cuaChiNhanh is not null && !cuaChiNhanh.Contains(h.DonViId) ? "không thuộc chi nhánh của đợt xét hủy"
                : dot.PhongId is not null && h.PhongId != dot.PhongId ? "không thuộc phông của đợt"
                : giaiTrinh == "" && (lyDo == LD.TRUNG_LAP || !hetHan.Contains(h.Id)) ? "phải ghi giải trình (hệ thống không tự xác định được hồ sơ đã hết hạn, hoặc lý do là trùng lặp)" : null;
            if (l is not null) loi.Add($"{h}: {l}");
        }
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Count > 10 ? loi.Take(10).Append($"… và {loi.Count - 10} hồ sơ khác") : loi);
        db.ThemHangLoat(ds.Select(h => new DongDanhMuc { DotId = dotId, HoSoId = h.Id, LyDo = lyDo, GiaiTrinh = giaiTrinh, NguoiThemId = nd.Id, TuDong = lyDo == LD.HET_HAN && hetHan.Contains(h.Id) }));
        return ds.Count;
    });

    public static void BoRa(KhoDb db, long dotId, long dongId) => db.TronVen(() =>
    {
        if (Khoa(db, dotId).TrangThai != TT.LAP_DANH_MUC) throw new LoiNghiepVu("Danh mục đã trình Hội đồng, không bỏ ra được.");
        var d = db.DongHieuLuc(dotId).FirstOrDefault(x => x.Id == dongId) ?? throw new LoiNghiepVu("Hồ sơ không còn trong danh mục.");
        d.ConTrongDanhMuc = false;
        db.SaveChanges();
    });

    private static void CanTep(KhoDb db, long dotId, params string[] loai)
    {
        var co = db.TepDot.Where(t => t.DotId == dotId).Select(t => t.Loai).Distinct().ToHashSet();
        var thieu = loai.Where(l => !co.Contains(l)).Select(LT.TatCa.Nhan).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu("Chưa tải bản quét: " + string.Join("; ", thieu) + ".");
    }

    /// <summary>Bước 1 xong: danh mục M16 và thuyết minh M17 đã ký, trình người có thẩm quyền, chuyển Hội đồng.</summary>
    public static void TrinhHoiDong(KhoDb db, long dotId) => db.TronVen(() =>
    {
        var dot = Khoa(db, dotId);
        if (dot.TrangThai != TT.LAP_DANH_MUC) throw new LoiNghiepVu("Đợt không ở bước lập danh mục.");
        if (!db.DongHieuLuc(dotId).Any()) throw new LoiNghiepVu("Danh mục chưa có hồ sơ nào.");
        CanTep(db, dotId, LT.M16, LT.M17);
        dot.TrangThai = TT.HOI_DONG;
        db.SaveChanges();
    });

    public static List<string> KiemTraHoiDong(KhoDb db, long dotId)
    {
        var tv = ThanhVien(db, dotId);
        var loi = new List<string>();
        if (tv.Count < SO_THANH_VIEN_TOI_THIEU) loi.Add($"Hội đồng phải có tối thiểu {SO_THANH_VIEN_TOI_THIEU} người (QĐ 424 Đ17 k3), hiện có {tv.Count}.");
        foreach (var (vt, ten) in new[] { (VT.CHU_TICH, "Chủ tịch"), (VT.THU_KY, "Thư ký") })
            if (tv.Count(t => t.VaiTro == vt) is not 1 and var n) loi.Add($"Hội đồng phải có đúng 1 {ten} (hiện có {n}).");
        return loi;
    }

    /// <summary>Tài khoản đang hoạt động thuộc chi nhánh của đợt, chưa là thành viên Hội đồng của đợt.</summary>
    public static IQueryable<NguoiDung> TaiKhoanChonDuoc(KhoDb db, DotXetHuy dot)
    {
        var (id, dv) = (dot.Id, dot.ChiNhanh?.DsIdCuaChiNhanh(db));
        return db.NguoiDung.Where(u => u.IsActive && (dv == null || u.DonViId != null && dv.Contains(u.DonViId.Value)) && !db.ThanhVienHoiDong.Any(t => t.DotId == id && t.ConHieuLuc && t.NguoiDungId == u.Id))
            .Include(u => u.DonVi).OrderBy(u => u.HoTen).ThenBy(u => u.Username);
    }

    private static DotXetHuy KhoaHoiDong(KhoDb db, long dotId) =>
        Khoa(db, dotId) is { TrangThai: TT.HOI_DONG } d ? d : throw new LoiNghiepVu("Đợt không ở bước Hội đồng xem xét.");

    private static ThanhVienHoiDong KhoaThanhVien(KhoDb db, long dotId, long tvId) =>
        db.KhoaMot<ThanhVienHoiDong>(tvId) is { ConHieuLuc: true } t && t.DotId == dotId ? t : throw new LoiNghiepVu("Thành viên không còn trong Hội đồng.");

    /// <summary>Thành phần Hội đồng đổi: bản tổng hợp cũ không còn đúng, phải tổng hợp lại.</summary>
    private static void BoTongHop(KhoDb db, DotXetHuy dot)
    {
        if (dot.TongHopLuc is null) return;
        dot.TongHopLuc = null;
        db.SaveChanges();
    }

    public static void ThemThanhVien(KhoDb db, long dotId, ThanhVienHoiDong tv) => db.TronVen(() =>
    {
        var dot = KhoaHoiDong(db, dotId);
        if (tv.NguoiDungId is { } u && !TaiKhoanChonDuoc(db, dot).Any(x => x.Id == u)) throw new LoiNghiepVu("Tài khoản không thuộc chi nhánh của đợt, đã khóa hoặc đã có trong Hội đồng.");
        tv.DotId = dotId;
        db.Add(tv);
        db.SaveChanges();
        BoTongHop(db, dot);
    });

    /// <summary>Gắn tài khoản cho thành viên đã ghi tên trước đó.</summary>
    public static ThanhVienHoiDong GanTaiKhoan(KhoDb db, long dotId, long tvId, long? taiKhoanId) => db.TronVen(() =>
    {
        var dot = KhoaHoiDong(db, dotId);
        var tv = KhoaThanhVien(db, dotId, tvId);
        if (tv.NguoiDungId is not null) throw new LoiNghiepVu("Thành viên đã có tài khoản. Muốn đổi thì bỏ thành viên rồi thêm lại.");
        if (tv.GuiLuc is not null) throw new LoiNghiepVu("Đã ghi ý kiến theo phiếu giấy của thành viên này. Muốn đổi thì bỏ rồi thêm lại.");
        tv.NguoiDung = TaiKhoanChonDuoc(db, dot).FirstOrDefault(u => u.Id == taiKhoanId) ?? throw new LoiNghiepVu("Chọn tài khoản thuộc chi nhánh của đợt và chưa có trong Hội đồng.");
        db.SaveChanges();
        return tv;
    });

    public static ThanhVienHoiDong BoThanhVien(KhoDb db, long dotId, long tvId) => db.TronVen(() =>
    {
        var dot = KhoaHoiDong(db, dotId);
        var tv = KhoaThanhVien(db, dotId, tvId);
        tv.ConHieuLuc = false;
        db.SaveChanges();
        BoTongHop(db, dot);
        return tv;
    });

    /// <summary>Ghi ý kiến của một thành viên. giuLai: {id dòng danh mục: lý do}; dòng không có trong đó là đồng ý hủy.
    /// Thành viên có tài khoản thì chỉ chính người đó ghi; chưa có tài khoản thì lưu trữ ghi theo phiếu giấy.</summary>
    public static void GuiYKien(KhoDb db, long dotId, long tvId, NguoiDung nd, Dictionary<long, string> giuLai, string yKienChung) => db.TronVen(() =>
    {
        KhoaHoiDong(db, dotId);
        var tv = KhoaThanhVien(db, dotId, tvId);
        if (tv.NguoiDungId is { } u && u != nd.Id) throw new LoiNghiepVu("Thành viên này có tài khoản, phải tự cho ý kiến.");
        var dong = db.DongHieuLuc(dotId).Include(d => d.HoSo).ToDictionary(d => d.Id);
        giuLai = giuLai.Where(x => dong.ContainsKey(x.Key)).ToDictionary(x => x.Key, x => x.Value.Trim());
        var thieu = giuLai.Where(x => x.Value == "").Select(x => dong[x.Key].HoSo.ToString()).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu("Ghi lý do đề nghị giữ lại: " + Nam(thieu) + (thieu.Count > 5 ? $" … và {thieu.Count - 5} hồ sơ khác" : "") + ".");
        var cu = db.YKienGiuLai.Where(y => y.ThanhVienId == tvId).OrderBy(y => y.DongId).ToList();
        foreach (var (id, lyDo) in giuLai)
        {
            var y = cu.Find(x => x.DongId == id);
            if (y is null) db.Add(y = new() { ThanhVienId = tvId, DongId = id });
            (y.GiuLai, y.LyDo) = (true, lyDo);
            db.SaveChanges();
        }
        foreach (var y in cu.Where(y => y.GiuLai && !giuLai.ContainsKey(y.DongId))) y.GiuLai = false;
        db.SaveChanges();
        (tv.YKienChung, tv.GuiLuc, tv.NguoiGhiId) = (yKienChung.Trim(), Gio.BayGio(), nd.Id);
        db.SaveChanges();
    });

    /// <summary>Tổng hợp ý kiến các thành viên vào danh mục và biên bản M18: kết luận theo đa số, ghi đủ ý kiến khác nhau (QĐ 424 Đ17 k4).
    /// Ngang nhau thì chưa có đa số đồng ý hủy: để giữ lại, Hội đồng thảo luận rồi sửa ở danh mục. Trả về số hồ sơ có ý kiến ngang nhau.</summary>
    public static int TongHopYKien(KhoDb db, long dotId) => db.TronVen(() =>
    {
        var dot = KhoaHoiDong(db, dotId);
        var tv = ThanhVien(db, dotId);
        var chua = tv.Where(t => t.GuiLuc is null).Select(t => t.HoTen).ToList();
        if (tv.Count == 0 || chua.Count > 0) throw new LoiNghiepVu("Chưa đủ ý kiến của các thành viên" + (chua.Count > 0 ? ": " + string.Join(", ", chua) : "") + ".");
        var dong = db.DongHieuLuc(dotId).Include(d => d.HoSo).ThuTuMacDinh().ToList();
        var ten = tv.ToDictionary(t => t.Id, t => t.HoTen);
        var tvIds = ten.Keys.ToList();
        var yk = db.YKienGiuLai.Where(y => tvIds.Contains(y.ThanhVienId) && y.GiuLai).OrderBy(y => y.DongId).ThenBy(y => y.ThanhVienId).ToList();
        var (theoDong, theoTv) = (yk.ToLookup(y => y.DongId), yk.ToLookup(y => y.ThanhVienId));
        var (n, ngang) = (tv.Count, 0);
        foreach (var d in dong)
        {
            var ds = theoDong[d.Id].ToList();
            var (giu, chu) = (ds.Count > 0 && ds.Count * 2 >= n, "");
            if (ds.Count > 0) chu = $"{ds.Count}/{n} thành viên đề nghị giữ lại: " + string.Join("; ", ds.Select(y => $"{ten[y.ThanhVienId]}: {y.LyDo}"));
            if (ds.Count > 0 && ds.Count * 2 == n)
            {
                ngang++;
                chu = "Ý kiến ngang nhau, chưa có đa số đồng ý hủy. " + chu;
            }
            (d.GiuLai, d.YKienHoiDong) = (giu, chu);
        }
        db.SaveChanges();
        var ma = dong.ToDictionary(d => d.Id, d => d.HoSo.Ma != "" ? d.HoSo.Ma : d.HoSo.ToString());
        dot.YKienHop = string.Join("\n", tv.Select(t =>
        {
            var ds = theoTv[t.Id].ToList();
            var y = ds.Count > 0
                ? $"đồng ý hủy {dong.Count - ds.Count}/{dong.Count} hồ sơ, đề nghị giữ lại {ds.Count} hồ sơ: " + string.Join("; ", ds.Select(x => $"{ma[x.DongId]} ({x.LyDo})"))
                : $"đồng ý hủy toàn bộ {dong.Count} hồ sơ trong danh mục";
            return $"- {t.HoTen}, {t.ChucVu} ({t.VaiTroHienThi}): {y}." + (t.YKienChung != "" ? $" Ý kiến khác: {t.YKienChung}" : "");
        }));
        dot.TongHopLuc = Gio.BayGio();
        db.SaveChanges();
        return ngang;
    });

    /// <summary>Có ý kiến mới hơn lần tổng hợp cuối.</summary>
    public static bool CanTongHop(DotXetHuy dot, List<ThanhVienHoiDong> tv) => tv.Max(t => t.GuiLuc) is { } cuoi && (dot.TongHopLuc is null || cuoi > dot.TongHopLuc);

    /// <summary>Hội đồng có dùng tài khoản hoặc đã có ý kiến trên hệ thống: phải đủ ý kiến, đã tổng hợp, và bản M18 đã ký phải là bản in sau lần
    /// tổng hợp cuối. Hội đồng chỉ họp giấy (không ai gắn tài khoản) thì giữ cách làm cũ.</summary>
    private static void KiemTraYKien(KhoDb db, DotXetHuy dot)
    {
        var tv = ThanhVien(db, dot.Id);
        if (!tv.Exists(t => t.NguoiDungId is not null || t.GuiLuc is not null)) return;
        if (tv.FindAll(t => t.GuiLuc is null) is { Count: > 0 } chua) throw new LoiNghiepVu("Chưa có ý kiến của thành viên: " + string.Join(", ", chua.Select(t => t.HoTen)) + ".");
        if (CanTongHop(dot, tv)) throw new LoiNghiepVu("Có ý kiến thành viên chưa được tổng hợp. Bấm \"Tổng hợp ý kiến vào biên bản\".");
        if (!db.TepDot.Any(t => t.DotId == dot.Id && t.Loai == LT.M18 && t.ThoiDiem >= dot.TongHopLuc))
            throw new LoiNghiepVu("Bản quét M18 tải lên trước lần tổng hợp ý kiến cuối. In lại M18, ký và tải bản quét mới.");
    }

    /// <summary>Bước 2 xong: Hội đồng đã họp, biên bản M18 đã ký. Dòng giữ lại và ý kiến đã ghi trên từng dòng.</summary>
    public static void GhiKetQuaHop(KhoDb db, long dotId) => db.TronVen(() =>
    {
        var dot = KhoaHoiDong(db, dotId);
        var loi = KiemTraHoiDong(db, dotId);
        if (dot.QdHoiDongSo.Trim() == "") loi.Add("Ghi số, ngày quyết định thành lập Hội đồng.");
        if (dot.NgayHop is null) loi.Add("Ghi thời gian họp Hội đồng.");
        if (loi.Count > 0) throw new LoiNghiepVu(loi);
        CanTep(db, dotId, LT.QD_HOI_DONG, LT.M18);
        KiemTraYKien(db, dot);
        if (db.DongHieuLuc(dotId).Any(d => d.GiuLai && d.YKienHoiDong == "")) throw new LoiNghiepVu("Ghi lý do Hội đồng đề nghị giữ lại cho từng hồ sơ giữ lại.");
        dot.TrangThai = TT.DA_HOP;
        db.SaveChanges();
    });

    /// <summary>Bước 3, 4: (thẩm định nếu thuộc đối tượng) và quyết định hủy M19. Khóa hồ sơ: chuyển "chờ tiêu hủy".</summary>
    public static void GhiQuyetDinh(KhoDb db, long dotId, string so, DateOnly ngay, string nguoiKy) => db.TronVen(() =>
    {
        var dot = Khoa(db, dotId);
        if (dot.TrangThai != TT.DA_HOP) throw new LoiNghiepVu("Hội đồng chưa họp xong.");
        if (ngay > Gio.HomNay()) throw new LoiNghiepVu("Ngày quyết định không được sau ngày hôm nay.");
        if (dot.NgayHop is { } hop && ngay < DateOnly.FromDateTime(Gio.DiaPhuong(hop))) throw new LoiNghiepVu("Ngày quyết định không được trước ngày họp Hội đồng.");
        if (dot.ThuocDoiTuongThamDinh)
        {
            if (dot.ThamDinhSo.Trim() == "") throw new LoiNghiepVu("Ghi số, ngày văn bản thẩm định (QT 2719 Đ13 Bước 3).");
            CanTep(db, dotId, LT.THAM_DINH);
        }
        CanTep(db, dotId, LT.M19);
        var ids = db.DongHieuLuc(dotId).Where(d => !d.GiuLai).Select(d => d.HoSoId).ToList();
        if (ids.Count == 0) throw new LoiNghiepVu("Hội đồng đề nghị giữ lại toàn bộ; không có hồ sơ để hủy. Hãy dừng đợt.");
        db.KhoaDong<HoSo>(ids);
        var ds = db.HoSo.Where(h => ids.Contains(h.Id)).ThuTuMacDinh().ToList();
        if (ds.FindAll(h => !DUOC_XET.Contains(h.TrangThai)) is { Count: > 0 } sai) throw new LoiNghiepVu("Hồ sơ không còn ở lưu trữ: " + Nam(sai));
        if (db.HoSo.DangSuDung().Where(h => ids.Contains(h.Id)).ThuTuMacDinh().Take(5).ToList() is { Count: > 0 } muon) throw new LoiNghiepVu("Hồ sơ đang cho mượn, phải nhận lại trước: " + Nam(muon));
        foreach (var h in ds) h.TrangThai = HS.CHO_HUY;
        db.SaveChanges();
        (dot.QdHuySo, dot.QdHuyNgay, dot.QdHuyNguoiKy, dot.TrangThai) = (so, ngay, nguoiKy, TT.DA_QUYET_DINH);
        db.SaveChanges();
    });

    public static DateOnly? HanHuy(KhoDb db, DotXetHuy dot) => dot.QdHuyNgay?.AddDays(db.CauHinhChung.HUY_HAN_THUC_HIEN_NGAY);

    public static void GhiBanGiao(KhoDb db, long dotId, DateOnly ngay, string benGiao, string benNhan) => db.TronVen(() =>
    {
        var dot = Khoa(db, dotId);
        if (dot.TrangThai != TT.DA_QUYET_DINH) throw new LoiNghiepVu("Đợt chưa có quyết định hủy.");
        if (ngay < dot.QdHuyNgay || ngay > Gio.HomNay()) throw new LoiNghiepVu("Ngày bàn giao phải từ ngày quyết định đến hôm nay.");
        CanTep(db, dotId, LT.M20);
        (dot.BanGiaoNgay, dot.BanGiaoBenGiao, dot.BanGiaoBenNhan, dot.TrangThai) = (ngay, benGiao, benNhan, TT.DA_BAN_GIAO);
        db.SaveChanges();
    });

    /// <summary>Biên bản hủy M21: hồ sơ chuyển "đã tiêu hủy". Không xóa bản ghi nào.</summary>
    public static void GhiDaHuy(KhoDb db, long dotId, DateOnly ngay, string noi, string phuongPhap, string thanhPhan) => db.TronVen(() =>
    {
        var dot = Khoa(db, dotId);
        if (dot.TrangThai != TT.DA_BAN_GIAO) throw new LoiNghiepVu("Đợt chưa bàn giao tài liệu để hủy.");
        if (ngay < dot.BanGiaoNgay || ngay > Gio.HomNay()) throw new LoiNghiepVu("Ngày hủy phải từ ngày bàn giao đến hôm nay.");
        CanTep(db, dotId, LT.M21);
        var ids = db.DongHieuLuc(dotId).Where(d => !d.GiuLai).Select(d => d.HoSoId).ToList();
        db.KhoaDong<HoSo>(ids);
        foreach (var h in db.HoSo.Where(h => ids.Contains(h.Id)).ThuTuMacDinh().ToList()) h.TrangThai = HS.DA_HUY;
        db.SaveChanges();
        db.DongHieuLuc(dotId).Where(d => !d.GiuLai).ExecuteUpdate(s => s.SetProperty(d => d.DaHuy, true));
        (dot.HuyNgay, dot.HuyNoi, dot.HuyPhuongPhap, dot.HuyThanhPhan, dot.TrangThai) = (ngay, noi, phuongPhap, thanhPhan, TT.HOAN_TAT);
        db.SaveChanges();
    });

    /// <summary>Dừng đợt trước khi có quyết định hủy (ví dụ người có thẩm quyền không đồng ý).</summary>
    public static void Dung(KhoDb db, long dotId, string lyDo) => db.TronVen(() =>
    {
        var dot = Khoa(db, dotId);
        if (dot.TrangThai is not (TT.LAP_DANH_MUC or TT.HOI_DONG or TT.DA_HOP)) throw new LoiNghiepVu("Đã có quyết định hủy, không dừng được.");
        if (lyDo.Trim() == "") throw new LoiNghiepVu("Ghi lý do dừng.");
        (dot.LyDoDung, dot.TrangThai) = (lyDo.Trim(), TT.DUNG);
        db.SaveChanges();
    });

    /// <summary>QĐ 424 Đ18 k5b: hồ sơ về việc hủy bảo quản ít nhất 20 năm kể từ ngày hủy.</summary>
    public static int? LuuDenNam(KhoDb db, DotXetHuy dot) => dot.HuyNgay?.Year + db.CauHinhChung.HUY_LUU_HO_SO_NAM;

    /// <summary>Đợt đã có quyết định nhưng chưa hủy xong sau 15 ngày.</summary>
    public static IQueryable<DotXetHuy> QuaHanHuy(KhoDb db)
    {
        var moc = Gio.HomNay().AddDays(-db.CauHinhChung.HUY_HAN_THUC_HIEN_NGAY);
        return db.DotXetHuy.Where(d => (d.TrangThai == TT.DA_QUYET_DINH || d.TrangThai == TT.DA_BAN_GIAO) && d.QdHuyNgay < moc);
    }
}
