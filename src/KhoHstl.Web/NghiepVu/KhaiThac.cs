using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using HT = KhoHstl.DuLieu.PhieuYeuCau.CacHinhThuc;
using TH = KhoHstl.DuLieu.HoSo.CacTrangThai;
using TT = KhoHstl.DuLieu.PhieuYeuCau.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>Quyền khai thác tài liệu.</summary>
public static class QK
{
    public const string LAP_THAY = "khai_thac.lap_phieu_thay", GIAO_NHAN = "khai_thac.giao_nhan", DUYET = "khai_thac.phe_duyet", XEM_TAT_CA = "khai_thac.xem_tat_ca";
}

/// <summary>Nghiệp vụ sử dụng tài liệu lưu trữ (QT 2719 Điều 12).</summary>
public static class KhaiThac
{
    private static PhieuYeuCau Khoa(KhoDb db, long id) => db.KhoaMot<PhieuYeuCau>(id)!;

    public static IQueryable<PhieuYeuCau> QuaHan(this IQueryable<PhieuYeuCau> q) { var nay = Gio.HomNay(); return q.Where(p => p.TrangThai == TT.DANG_SU_DUNG && p.HanTra < nay); }

    /// <summary>Chi nhánh xác nhận 02/12/2026: ai mượn cũng được; người có tài khoản gắn đơn vị tự lập phiếu cho mình.</summary>
    public static bool LapDuoc(KhoDb db, NguoiDung u) => u.DonViId is not null || db.CoQuyen(u, QK.LAP_THAY);
    public static bool XemTatCa(KhoDb db, NguoiDung u) => new[] { QK.XEM_TAT_CA, QK.GIAO_NHAN, QK.DUYET }.Any(m => db.CoQuyen(u, m));
    public static IQueryable<PhieuYeuCau> PhieuTrongPhamVi(this KhoDb db, NguoiDung u) =>
        XemTatCa(db, u) ? db.PhieuYeuCau : db.PhieuYeuCau.Where(p => p.NguoiLapId == u.Id || p.NguoiSuDungId == u.Id);

    public static void Gui(KhoDb db, long id, NguoiDung nd) => db.TronVen(() =>
    {
        var p = Khoa(db, id);
        if (!p.SuaDuoc) throw new LoiNghiepVu("Phiếu không ở trạng thái đang lập.");
        if (p.NguoiLapId != nd.Id) throw new LoiNghiepVu("Chỉ người lập phiếu được gửi.");
        if (!p.DaDuyetVanBan) throw new LoiNghiepVu("Xác nhận Văn bản/Tờ trình đề nghị đã được lãnh đạo duyệt trước khi gửi.");
        p.KiemTra(db);
        (p.TrangThai, p.ThoiDiemGui) = (TT.CHO_KIEM_TRA, Gio.BayGio());
        db.SaveChanges();
    });

    /// <summary>Phiếu do người không có tài khoản lập từ máy trong mạng nội bộ: gửi thẳng cho người quản lý kho kiểm tra.
    /// Giới hạn số phiếu mỗi máy mỗi giờ; ghi nhật ký kèm địa chỉ máy.</summary>
    public static void LapKhongDangNhap(KhoDb db, PhieuYeuCau p, string? ip) => db.TronVen(() =>
    {
        db.Khoa("phieu_khong_dang_nhap");
        var tu = Gio.BayGio().AddHours(-1);
        var daLap = db.PhieuYeuCau.Count(x => x.KhongDangNhap && x.IpLap == ip && x.NgayTao >= tu);
        if (daLap >= CauHinh.Chung.PHIEU_KHONG_DANG_NHAP_MOI_GIO) throw new LoiNghiepVu($"Máy này đã lập {daLap} phiếu trong 1 giờ qua. Vui lòng thử lại sau hoặc liên hệ cán bộ lưu trữ.");
        if (!p.DaDuyetVanBan) throw new LoiNghiepVu("Xác nhận Văn bản/Tờ trình đề nghị đã được lãnh đạo duyệt trước khi gửi.");
        (p.NguoiLapId, p.NguoiSuDungId, p.BenNgoai, p.KhongDangNhap, p.IpLap) = (null, null, false, true, ip);
        p.KiemTra(db);
        (p.TrangThai, p.ThoiDiemGui) = (TT.CHO_KIEM_TRA, Gio.BayGio());
        db.Add(p);
        db.SaveChanges();
        db.Ghi(HD.TAO, null, "(không đăng nhập)", ip, "khai_thac.PhieuYeuCau", p.Id, $"{p} lập không đăng nhập: {p.HoTen}, {p.TenDonVi}, SĐT {p.SoDienThoai}");
    });

    public static void Huy(KhoDb db, long id, NguoiDung nd, string lyDo) => db.TronVen(() =>
    {
        var p = Khoa(db, id);
        if (p.NguoiLapId != nd.Id) throw new LoiNghiepVu("Chỉ người lập phiếu được hủy.");
        if (p.TrangThai is not (TT.NHAP or TT.TRA_LAI or TT.CHO_KIEM_TRA)) throw new LoiNghiepVu("Phiếu đã được kiểm tra, không hủy được.");
        (p.TrangThai, p.YKien) = (TT.DA_HUY, lyDo.Trim());
        db.SaveChanges();
    });

    /// <summary>Bước 3: người quản lý kho kiểm tra phiếu so với Văn bản/Tờ trình và giấy tờ (QĐ 424 Đ14 k2).</summary>
    public static void KiemTraPhieu(KhoDb db, long id, NguoiDung nd, bool dat, string yKien) => db.TronVen(() =>
    {
        var p = Khoa(db, id);
        if (p.TrangThai != TT.CHO_KIEM_TRA) throw new LoiNghiepVu("Phiếu không ở trạng thái chờ kiểm tra.");
        if (nd.Id == p.NguoiLapId) throw new LoiNghiepVu("Người lập phiếu không tự kiểm tra phiếu của mình.");
        if (!dat && yKien.Trim() == "") throw new LoiNghiepVu("Ghi lý do trả lại để người lập bổ sung.");
        (p.NguoiKiemTraId, p.ThoiDiemKiemTra) = (nd.Id, Gio.BayGio());
        // Phiếu lập không đăng nhập không ai sửa tiếp được: không đạt thì kết thúc, người yêu cầu lập phiếu mới.
        (p.TrangThai, p.YKien) = (dat ? TT.CHO_DUYET : p.KhongDangNhap ? TT.TU_CHOI : TT.TRA_LAI, yKien.Trim());
        db.SaveChanges();
    });

    /// <summary>Bước 4: Lãnh đạo lưu trữ hiện hành (hoặc người được ủy quyền) duyệt.</summary>
    public static void Duyet(KhoDb db, long id, NguoiDung nd, bool dongY, string yKien) => db.TronVen(() =>
    {
        var p = Khoa(db, id);
        if (p.TrangThai != TT.CHO_DUYET) throw new LoiNghiepVu("Phiếu không ở trạng thái chờ duyệt.");
        if (nd.Id == p.NguoiLapId || nd.Id == p.NguoiKiemTraId || nd.Id == p.NguoiSuDungId) throw new LoiNghiepVu("Người lập, người sử dụng hoặc người kiểm tra phiếu không tự duyệt.");
        if (!dongY && yKien.Trim() == "") throw new LoiNghiepVu("Ghi lý do không duyệt.");
        (p.NguoiDuyetId, p.ThoiDiemDuyet) = (nd.Id, Gio.BayGio());
        (p.TrangThai, p.YKien) = (dongY ? TT.DA_DUYET : TT.TU_CHOI, yKien.Trim());
        db.SaveChanges();
    });

    /// <summary>Bước 5, 6: tra tìm, giao tài liệu; lập M14 và ghi sổ M12.</summary>
    public static void Giao(KhoDb db, long id, NguoiDung nd, List<long> dsHoSo, int soLuong, string nguoiKyBanSao, string ghiChu) => db.TronVen(() =>
    {
        var p = Khoa(db, id);
        if (p.TrangThai != TT.DA_DUYET) throw new LoiNghiepVu("Phiếu chưa được duyệt.");
        if (nd.Id == p.NguoiLapId || nd.Id == p.NguoiSuDungId) throw new LoiNghiepVu("Người quản lý kho không tự giao tài liệu cho chính mình.");
        if (dsHoSo.Count == 0) throw new LoiNghiepVu("Chọn ít nhất một hồ sơ đã tra tìm được.");
        if (soLuong <= 0) throw new LoiNghiepVu("Ghi số lượng giao.");
        if (p.HinhThuc == HT.BAN_SAO_XAC_THUC && nguoiKyBanSao.Trim() == "") throw new LoiNghiepVu("Ghi họ tên, chức vụ người ký bản sao có xác thực.");
        var ds = db.KhoaDong<HoSo>(dsHoSo);
        if (ds.Count != dsHoSo.Distinct().Count()) throw new LoiNghiepVu("Có hồ sơ không tồn tại.");
        static void Chan(IEnumerable<HoSo> sai, string loi) { if (sai.Take(5).ToList() is { Count: > 0 } s) throw new LoiNghiepVu(loi + string.Join("; ", s)); }
        Chan(ds.Where(h => h.TrangThai is TH.CHO_HUY or TH.DA_HUY), "Hồ sơ đã có quyết định hủy hoặc đã tiêu hủy: ");
        Chan(ds.Where(h => h.TrangThai == TH.DA_CHUYEN_DI), "Hồ sơ đã chuyển ra kho, chi nhánh khác: ");
        if (p.CanHoanTra)
        {
            Chan(ds.Where(h => h.TrangThai != TH.TRONG_KHO), "Hồ sơ chưa ở trong kho: ");
            Chan(db.HoSo.DangSuDung().Where(h => dsHoSo.Contains(h.Id)).ThuTuMacDinh().ToList(), "Hồ sơ đang được sử dụng theo phiếu khác: ");
        }
        p.DsHoSo.Clear();
        foreach (var h in ds) p.DsHoSo.Add(h);
        db.Add(new GiaoNhan { PhieuId = p.Id, NguoiGiaoId = nd.Id, ThoiGianGiao = Gio.BayGio(), SoLuong = soLuong, NguoiKyBanSao = nguoiKyBanSao.Trim(), GhiChu = ghiChu.Trim() });
        db.SaveChanges();
        p.TrangThai = p.CanHoanTra ? TT.DANG_SU_DUNG : TT.HOAN_TAT;
        db.SaveChanges();
    });

    /// <summary>Nhận lại: người quản lý kho kiểm tra từng tờ và tình trạng vật lý (QT 2719 Đ12 B6).</summary>
    public static void NhanLai(KhoDb db, long id, NguoiDung nd, string nguoiTra, string chucVuTra, string tinhTrang, bool daKiemTungTo) => db.TronVen(() =>
    {
        var p = Khoa(db, id);
        if (p.TrangThai != TT.DANG_SU_DUNG) throw new LoiNghiepVu("Phiếu không ở trạng thái đang sử dụng.");
        if (!daKiemTungTo) throw new LoiNghiepVu("Phải xác nhận đã kiểm tra từng tờ tài liệu.");
        if (nguoiTra.Trim() == "" || tinhTrang.Trim() == "") throw new LoiNghiepVu("Ghi họ tên người trả và tình trạng tài liệu.");
        var gn = db.GiaoNhan.Single(g => g.PhieuId == id);
        (gn.NguoiTra, gn.ChucVuTra, gn.TinhTrangTra) = (nguoiTra.Trim(), chucVuTra.Trim(), tinhTrang.Trim());
        (gn.ThoiGianTra, gn.NguoiNhanLaiId) = (Gio.BayGio(), nd.Id);
        db.SaveChanges();
        p.TrangThai = TT.HOAN_TAT;
        db.SaveChanges();
    });

    /// <summary>M15: phải có ít nhất 1 dòng có trích yếu.</summary>
    public static void LapBienBan(KhoDb db, BienBanHuHong bb, List<DongBienBan> dong) => db.TronVen(() =>
    {
        dong = dong.FindAll(d => d.TrichYeu != "");
        if (dong.Count == 0) throw new LoiNghiepVu("Ghi ít nhất một tài liệu bị hư hỏng hoặc mất.");
        if (bb.HoTen.Trim() == "") throw new LoiNghiepVu("Ghi họ tên người làm hư hỏng/mất tài liệu.");
        bb.HoTen = bb.HoTen.Trim();
        db.Add(bb);
        db.SaveChanges();
        foreach (var d in dong) d.BienBanId = bb.Id;
        db.ThemHangLoat(dong);
    });
}
