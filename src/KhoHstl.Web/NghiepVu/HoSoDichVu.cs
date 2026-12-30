using System.Globalization;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using TD = KhoHstl.DuLieu.DotNopLuu.CacTrangThai;
using TK = KhoHstl.DuLieu.DotNhapKho.CacTrangThai;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;
using TX = KhoHstl.DuLieu.DeXuatXoa.CacTrangThai;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;

namespace KhoHstl.NghiepVu;

/// <summary>Nghiệp vụ nộp lưu (QT 2719 Điều 6), nhập kho (Điều 11), nhập từ tệp và đề xuất xóa hồ sơ.</summary>
public static partial class HoSoDichVu
{
    private const string DOT = "ho_so.DotNopLuu", HO_SO = "ho_so.HoSo";

    private static HoSo KhoaHoSo(KhoDb db, long id) => db.KhoaMot<HoSo>(id) ?? throw new LoiNghiepVu("Hồ sơ không còn tồn tại; tải lại trang.");
    private static DotNopLuu KhoaDot(KhoDb db, long id) => db.KhoaMot<DotNopLuu>(id) ?? throw new LoiNghiepVu("Đợt nộp lưu không còn tồn tại; tải lại trang.");
    private static DotNhapKho KhoaNhapKho(KhoDb db, long id) => db.KhoaMot<DotNhapKho>(id) ?? throw new LoiNghiepVu("Đợt nhập kho không còn tồn tại; tải lại trang.");
    private static string CatLyDo(string? s) => (s ?? "").Trim() is { Length: > 0 } v ? v.Length > 2000 ? v[..2000] : v : throw new LoiNghiepVu("Phải ghi lý do.");

    // ---------------- Hồ sơ ----------------

    /// <summary>Hồ sơ mới phải gắn một loại của danh mục đang hiệu lực; thời hạn lấy từ danh mục.</summary>
    public static void ChuanBiHoSoMoi(HoSo h)
    {
        static LoiNghiepVu Loi(string s) => new(s) { TheoO = { ["loai_ho_so"] = s } };
        if (h.LoaiHoSo is null) throw Loi("Chọn loại hồ sơ theo danh mục đang hiệu lực.");
        if (h.LoaiHoSo.Bang.TrangThai != BangDanhMuc.CacTrangThai.HIEU_LUC) throw Loi("Loại hồ sơ không thuộc danh mục đang hiệu lực.");
        h.GanThoiHanTuDanhMuc();
    }

    public static HoSo ThemVaoDot(KhoDb db, HoSo h, long dotId, NguoiDung nd) => db.TronVen(() =>
    {
        var dot = KhoaDot(db, dotId);
        if (!dot.SuaDuoc) throw new LoiNghiepVu("Đợt nộp lưu đã gửi, không thêm được hồ sơ.");
        (h.DonVi, h.DonViId, h.DotNopLuu, h.DotNopLuuId, h.TrangThai, h.NguoiTao) = (dot.DonVi, dot.DonViId, dot, dot.Id, TT.NHAP, nd);
        ChuanBiHoSoMoi(h);
        var loi = h.KiemTraDayDu(db);
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Select(l => l.Loi)) { TheoO = loi.GroupBy(l => l.O).ToDictionary(g => g.Key, g => string.Join(' ', g.Select(l => l.Loi))) };
        db.Add(h);
        db.SaveChanges();
        return h;
    });

    public static void HuyNhap(KhoDb db, long id) => db.TronVen(() =>
    {
        var h = KhoaHoSo(db, id);
        if (h.TrangThai != TT.NHAP) throw new LoiNghiepVu("Chỉ hủy được hồ sơ đang lập trong đợt chưa gửi.");
        h.TrangThai = TT.HUY_NHAP;
        db.SaveChanges();
    });

    public static void BoKhoiDotNopLuu(KhoDb db, long id, NguoiDung? nd) => db.TronVen(() =>
    {
        var h = KhoaHoSo(db, id);
        if (h.TrangThai != TT.NHAP || h.DotNopLuu is not { SuaDuoc: true } dot) throw new LoiNghiepVu("Chỉ bỏ được hồ sơ khỏi đợt chưa gửi.");
        h.DotNopLuu = null;
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: HO_SO, doiTuongId: h.Id, moTa: $"Bỏ hồ sơ {h.Ma} khỏi đợt nộp lưu {dot.Id}");
    });

    /// <summary>
    /// Nút "Nộp lưu" trên trang lập hồ sơ (05/12/2026): hồ sơ đã kết thúc vào đợt nộp lưu đang lập của đơn vị; chưa có đợt đang lập thì tạo
    /// một đợt. Ai mở được trang lập hồ sơ đều bấm được. Gửi đợt cho lưu trữ vẫn cần tài khoản có quyền lập hồ sơ của đơn vị.
    /// </summary>
    public static (DotNopLuu Dot, bool TaoMoi) NopLuuHoSoDaLap(KhoDb db, long id, NguoiDung? nd = null) => db.TronVen(() =>
    {
        var h = KhoaHoSo(db, id);
        if (h.TrangThai != TT.NHAP || h.DotNopLuuId is not null) throw new LoiNghiepVu("Hồ sơ đã ở trong đợt nộp lưu hoặc không còn ở bước lập.");
        if (!db.ChungTuKetThuc.Any(c => c.HoSoId == h.Id)) throw new LoiNghiepVu("Kết thúc hồ sơ trước khi nộp lưu.");
        db.KhoaMot<DonVi>(h.DonViId); // hai người cùng bấm: chỉ tạo một đợt
        var dot = db.DotNopLuu.Where(d => d.DonViId == h.DonViId && d.TrangThai == TD.NHAP).OrderByDescending(d => d.NgayTao).ThenByDescending(d => d.Id).FirstOrDefault();
        var taoMoi = dot is null;
        if (dot is null)
        {
            db.Add(dot = new() { DonViId = h.DonViId, NguoiLapId = nd?.Id, GhiChu = "Tạo khi bấm Nộp lưu trên trang lập hồ sơ." });
            db.SaveChanges();
        }
        h.DotNopLuuId = dot.Id;
        db.SaveChanges();
        return (dot, taoMoi);
    });

    /// <summary>Hủy hồ sơ phòng mở nhầm hoặc không dùng, chỉ khi chưa vào đợt nộp lưu. Không xóa khỏi CSDL: văn bản và nhật ký còn nguyên.</summary>
    public static HoSo HuyHoSoDangLap(KhoDb db, long id) => db.TronVen(() =>
    {
        var h = KhoaHoSo(db, id);
        if (h.TrangThai != TT.NHAP || h.DotNopLuuId is not null) throw new LoiNghiepVu("Chỉ hủy được hồ sơ đang lập, chưa đưa vào đợt nộp lưu.");
        h.TrangThai = TT.HUY_NHAP;
        db.SaveChanges();
        return h;
    });

    /// <summary>Phòng còn sửa được văn bản, chứng từ kết thúc: hồ sơ đang lập, chưa gửi nộp lưu.</summary>
    public static bool ConLap(HoSo h) => h.TrangThai == TT.NHAP && h.DotNopLuu is null or { SuaDuoc: true };
    public static bool SuaDuocKhiLap(KhoDb db, NguoiDung nd, HoSo h) => ConLap(h) && db.CoQuyen(nd, QH.LAP, h.DonViId);

    // ---------------- Nộp lưu ----------------

    public static void GuiDot(KhoDb db, long dotId, NguoiDung nd) => db.TronVen(() =>
    {
        var dot = KhoaDot(db, dotId);
        if (dot.TrangThai != TD.NHAP) throw new LoiNghiepVu("Đợt này không ở trạng thái đang lập.");
        if (db.HoSo.Where(h => h.DotNopLuuId == dot.Id && h.TrangThai == TT.NHAP).ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, TT.CHO_TIEP_NHAN)) == 0)
            throw new LoiNghiepVu("Đợt chưa có hồ sơ nào.");
        (dot.TrangThai, dot.NguoiGuiId, dot.ThoiDiemGui) = (TD.CHO_TIEP_NHAN, nd.Id, Gio.BayGio());
        db.SaveChanges();
    });

    /// <summary>Xóa đợt đang lập không còn hồ sơ nào đang xử lý: chỉ đánh dấu "đã xóa", giữ vết. Đợt đã gửi đi thì không xóa.</summary>
    public static void XoaDotTrong(KhoDb db, long dotId, NguoiDung nd) => db.TronVen(() =>
    {
        var dot = KhoaDot(db, dotId);
        if (dot.TrangThai != TD.NHAP) throw new LoiNghiepVu("Chỉ xóa được đợt còn đang lập.");
        if (dot.HoSoHieuLuc(db).Any()) throw new LoiNghiepVu("Đợt còn hồ sơ. Hủy hoặc rút hết hồ sơ khỏi đợt trước khi xóa.");
        dot.TrangThai = TD.DA_XOA;
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: DOT, doiTuongId: dot.Id, moTa: $"Xóa đợt nộp lưu số {dot.Id} của {dot.DonVi.Ten} (đợt trống, chưa gửi)");
    });

    /// <summary>Lưu trữ không nhận hồ sơ chưa đầy đủ, chưa biên mục (QT 2719 Điều 6): trả lại để đơn vị hoàn chỉnh.</summary>
    public static void TraLaiDot(KhoDb db, long dotId, NguoiDung nd, string? lyDo) => db.TronVen(() =>
    {
        lyDo = (lyDo ?? "").Trim();
        if (lyDo == "") throw new LoiNghiepVu("Phải ghi lý do trả lại.");
        var dot = KhoaDot(db, dotId);
        if (dot.TrangThai != TD.CHO_TIEP_NHAN) throw new LoiNghiepVu("Chỉ trả lại đợt đang chờ tiếp nhận.");
        // trả về phòng: bỏ phông, số đã giữ chỗ (nếu cấp nhập đã ghi trước khi bị kiểm soát trả lại)
        db.HoSo.Where(h => h.DotNopLuuId == dot.Id && h.TrangThai == TT.CHO_TIEP_NHAN).ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, TT.NHAP)
            .SetProperty(h => h.PhongId, (long?)null).SetProperty(h => h.SoQuanLy, (int?)null).SetProperty(h => h.HoSoSo, (int?)null));
        (dot.TrangThai, dot.LyDoTraLai) = (TD.NHAP, lyDo);
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: DOT, doiTuongId: dot.Id, moTa: $"Lưu trữ trả lại đơn vị đợt nộp lưu {dot.Id}: {lyDo}");
    });

    /// <summary>Gợi ý số quản lý và hồ sơ số tiếp theo, liên tục trong phông.</summary>
    public static List<(int QuanLy, int HoSo)> GoiYSo(KhoDb db, Phong phong, int soLuong)
    {
        var (a, b) = (phong.SoTiepTheo(db, true), phong.SoTiepTheo(db, false));
        return [.. Enumerable.Range(0, soLuong).Select(i => (a + i, b + i))];
    }

    /// <summary>
    /// danhSo: số quản lý và hồ sơ số do cán bộ lưu trữ xác nhận (gợi ý, sửa được). kyHieu: ký hiệu thông tin (mã hồ sơ) cán bộ lưu trữ ghi
    /// cho từng hồ sơ, từng tập khi tiếp nhận (quyết định 05/12/2026); hệ thống chỉ chặn trống và trùng. null: giữ ký hiệu đang có.
    /// </summary>
    public static void TiepNhanDot(KhoDb db, long dotId, NguoiDung nd, Phong phong, Dictionary<long, (int QuanLy, int HoSo)> danhSo, Dictionary<long, string>? kyHieu = null) => db.TronVen(() =>
    {
        db.Khoa("so_ho_so");
        var dot = KhoaDot(db, dotId);
        if (dot.TrangThai != TD.CHO_TIEP_NHAN) throw new LoiNghiepVu("Đợt này không ở trạng thái chờ tiếp nhận.");
        if (nd.Id == dot.NguoiLapId || nd.Id == dot.NguoiGuiId) throw new LoiNghiepVu("Người lập hoặc gửi đợt nộp lưu không được tự tiếp nhận.");
        if (!phong.ConSuDung) throw new LoiNghiepVu("Phông đã ngừng sử dụng.");
        var ds = db.KhoaDong<HoSo>(db.HoSo.Where(h => h.DotNopLuuId == dot.Id && h.TrangThai == TT.CHO_TIEP_NHAN).Select(h => h.Id).ToList());
        kyHieu = (kyHieu ?? ds.ToDictionary(h => h.Id, h => h.Ma)).ToDictionary(x => x.Key, x => x.Value.Trim());
        if (!ds.Select(h => h.Id).ToHashSet().SetEquals(danhSo.Keys) || !danhSo.Keys.ToHashSet().SetEquals(kyHieu.Keys)) throw new LoiNghiepVu("Danh sách đánh số không khớp với hồ sơ của đợt.");
        if (kyHieu.Values.Any(v => v == "")) throw new LoiNghiepVu("Ghi ký hiệu thông tin (mã hồ sơ) cho từng hồ sơ, từng tập.");
        if (kyHieu.Values.Any(v => v.Length > 60)) throw new LoiNghiepVu("Ký hiệu thông tin dài quá 60 ký tự.");
        var lap = kyHieu.Values.GroupBy(v => v.ToLowerInvariant()).Where(g => g.Count() > 1).SelectMany(g => g).Distinct().Order(ThuTuPython.Chung).ToList();
        if (lap.Count > 0) throw new LoiNghiepVu("Ký hiệu bị lặp trong đợt: " + string.Join(", ", lap));
        var (ids, hoa) = (danhSo.Keys.ToList(), kyHieu.Values.Select(v => v.ToUpperInvariant()).ToList());
        var daDung = db.HoSo.Where(h => h.DonViId == dot.DonViId && h.TrangThai != TT.HUY_NHAP && hoa.Contains(h.Ma.ToUpper()) && !ids.Contains(h.Id)).Select(h => h.Ma).ToList();
        if (daDung.Count > 0) throw new LoiNghiepVu("Ký hiệu đã có trong đơn vị: " + string.Join(", ", daDung.Order(ThuTuPython.Chung)));
        var (soQl, soHs) = (danhSo.Values.Select(v => v.QuanLy).ToList(), danhSo.Values.Select(v => v.HoSo).ToList());
        if (soQl.Concat(soHs).Any(x => x <= 0)) throw new LoiNghiepVu("Số quản lý và hồ sơ số phải là số nguyên dương.");
        if (soQl.Distinct().Count() != soQl.Count || soHs.Distinct().Count() != soHs.Count) throw new LoiNghiepVu("Có số bị lặp trong đợt.");
        var khac = db.HoSo.Where(h => h.PhongId == phong.Id && !ids.Contains(h.Id)); // nhập lại sau khi bị trả: bỏ qua số của chính các hồ sơ này
        var trung = khac.Where(h => h.SoQuanLy != null && soQl.Contains(h.SoQuanLy.Value)).Select(h => h.SoQuanLy!.Value).Distinct().ToList().Order().Select(x => $"số quản lý {x}")
            .Concat(khac.Where(h => h.HoSoSo != null && soHs.Contains(h.HoSoSo.Value)).Select(h => h.HoSoSo!.Value).Distinct().ToList().Order().Select(x => $"hồ sơ số {x}")).ToList();
        if (trung.Count > 0) throw new LoiNghiepVu("Số đã dùng trong phông: " + string.Join(", ", trung));
        // Hồ sơ vẫn "chờ tiếp nhận" đến khi lãnh đạo phê duyệt; số và ký hiệu đã giữ chỗ trong phông.
        // Nhập lại mà hoán đổi số với nhau: bỏ số cũ trước để không vướng ràng buộc duy nhất.
        db.HoSo.Where(h => ids.Contains(h.Id) && h.PhongId != null).ExecuteUpdate(s => s.SetProperty(h => h.SoQuanLy, (int?)null).SetProperty(h => h.HoSoSo, (int?)null));
        foreach (var h in ds)
        {
            (h.PhongId, h.Ma) = (phong.Id, kyHieu[h.Id]);
            (h.SoQuanLy, h.HoSoSo) = (danhSo[h.Id].QuanLy, danhSo[h.Id].HoSo);
            var e = db.Entry(h);
            e.Property(x => x.SoQuanLy).IsModified = e.Property(x => x.HoSoSo).IsModified = true;
            db.SaveChanges();
        }
        dot.TrangThai = TD.CHO_KIEM_SOAT;
        (dot.NguoiTiepNhanId, dot.ThoiDiemTiepNhan) = (nd.Id, Gio.BayGio());
        (dot.NguoiKiemSoatId, dot.NguoiDuyetId, dot.ThoiDiemKiemSoat, dot.ThoiDiemDuyet) = (null, null, null, null);
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: DOT, doiTuongId: dot.Id, moTa: $"Lưu trữ nhập đợt nộp lưu {dot.Id} ({ds.Count} hồ sơ), chuyển kiểm soát");
    });

    /// <summary>Cấp kiểm soát: đạt thì chuyển lãnh đạo phê duyệt; không đạt thì trả lại cấp nhập (có lý do). Người nhập đợt không tự kiểm soát.</summary>
    public static void KiemSoatDot(KhoDb db, long dotId, NguoiDung nd, bool dat, string? lyDo = "") => db.TronVen(() =>
    {
        var dot = KhoaDot(db, dotId);
        if (dot.TrangThai != TD.CHO_KIEM_SOAT) throw new LoiNghiepVu("Đợt này không ở bước chờ kiểm soát.");
        if (nd.Id == dot.NguoiTiepNhanId || nd.Id == dot.NguoiLapId || nd.Id == dot.NguoiGuiId) throw new LoiNghiepVu("Không tự kiểm soát đợt do chính mình lập, gửi hoặc nhập.");
        string moTa;
        if (dat)
        {
            (dot.TrangThai, dot.NguoiKiemSoatId, dot.ThoiDiemKiemSoat) = (TD.CHO_PHE_DUYET, nd.Id, Gio.BayGio());
            moTa = $"Kiểm soát đạt đợt nộp lưu {dot.Id}, chuyển lãnh đạo phê duyệt";
        }
        else
        {
            var ly = CatLyDo(lyDo);
            (dot.TrangThai, dot.LyDoTraLai) = (TD.CHO_TIEP_NHAN, $"Kiểm soát trả lại: {ly}");
            moTa = $"Kiểm soát trả lại cấp nhập đợt nộp lưu {dot.Id}: {ly}";
        }
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: DOT, doiTuongId: dot.Id, moTa: moTa);
    });

    /// <summary>Cấp phê duyệt (lãnh đạo): duyệt thì hồ sơ "đã nộp lưu", được nhập kho; không duyệt thì trả lại cấp kiểm soát (có lý do).</summary>
    public static void PheDuyetDot(KhoDb db, long dotId, NguoiDung nd, bool dat, string? lyDo = "") => db.TronVen(() =>
    {
        var dot = KhoaDot(db, dotId);
        if (dot.TrangThai != TD.CHO_PHE_DUYET) throw new LoiNghiepVu("Đợt này không ở bước chờ phê duyệt.");
        if (nd.Id == dot.NguoiTiepNhanId || nd.Id == dot.NguoiKiemSoatId || nd.Id == dot.NguoiLapId || nd.Id == dot.NguoiGuiId)
            throw new LoiNghiepVu("Không tự phê duyệt đợt do chính mình lập, gửi, nhập hoặc kiểm soát.");
        string moTa;
        if (dat)
        {
            var n = db.HoSo.Where(h => h.DotNopLuuId == dot.Id && h.TrangThai == TT.CHO_TIEP_NHAN).ExecuteUpdate(s => s.SetProperty(h => h.TrangThai, TT.DA_NOP_LUU));
            (dot.TrangThai, dot.NguoiDuyetId, dot.ThoiDiemDuyet) = (TD.DA_TIEP_NHAN, nd.Id, Gio.BayGio());
            moTa = $"Lãnh đạo phê duyệt đợt nộp lưu {dot.Id} ({n} hồ sơ), được nhập kho";
        }
        else
        {
            var ly = CatLyDo(lyDo);
            (dot.TrangThai, dot.NguoiKiemSoatId, dot.ThoiDiemKiemSoat, dot.LyDoTraLai) = (TD.CHO_KIEM_SOAT, null, null, $"Lãnh đạo trả lại: {ly}");
            moTa = $"Lãnh đạo trả lại cấp kiểm soát đợt nộp lưu {dot.Id}: {ly}";
        }
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: DOT, doiTuongId: dot.Id, moTa: moTa);
    });

    /// <summary>Ai được hủy một hồ sơ trong đợt ở từng bước (06/12/2026: chưa phê duyệt thì cấp đang giữ được xóa).</summary>
    public static readonly Dictionary<string, string> QUYEN_HUY_THEO_BUOC = new() { [TD.CHO_TIEP_NHAN] = QH.TIEP_NHAN, [TD.CHO_KIEM_SOAT] = QH.KIEM_SOAT, [TD.CHO_PHE_DUYET] = QH.DUYET };

    /// <summary>Cấp lưu trữ đang giữ đợt hủy một hồ sơ chưa được phê duyệt: chuyển "Hủy nhập", bỏ phông, số đã giữ chỗ.</summary>
    public static void HuyHoSoTrongDot(KhoDb db, long id, NguoiDung nd, string? lyDo) => db.TronVen(() =>
    {
        var ly = CatLyDo(lyDo);
        var h = KhoaHoSo(db, id);
        var quyen = QUYEN_HUY_THEO_BUOC.GetValueOrDefault(h.DotNopLuu?.TrangThai ?? "");
        if (h.TrangThai != TT.CHO_TIEP_NHAN || quyen is null) throw new LoiNghiepVu("Chỉ hủy được hồ sơ của đợt đang ở lưu trữ, chưa được phê duyệt.");
        if (!db.CoQuyen(nd, quyen)) throw new LoiNghiepVu("Đợt đang ở bước khác, bạn không phải người xử lý bước này.");
        var truoc = new Tui { ["trang_thai"] = h.TrangThai, ["ma"] = h.Ma, ["phong"] = h.PhongId, ["so_quan_ly"] = h.SoQuanLy, ["ho_so_so"] = h.HoSoSo };
        (h.TrangThai, h.PhongId, h.SoQuanLy, h.HoSoSo) = (TT.HUY_NHAP, null, null, null);
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: HO_SO, doiTuongId: h.Id, moTa: $"Hủy hồ sơ trong đợt nộp lưu {h.DotNopLuuId} ({h.DotNopLuu!.TrangThai}): {ly}",
            truoc: truoc, sau: new Tui { ["trang_thai"] = TT.HUY_NHAP });
    });

    // ---------------- Nhập kho ----------------

    /// <summary>Đổi người quản lý kho nhận khi đợt còn đang lập. Người mới phải có quyền nhập kho: nơi gọi kiểm tra.</summary>
    public static void DoiNguoiNhan(KhoDb db, long dotId, NguoiDung nd, NguoiDung moi) => db.TronVen(() =>
    {
        var dot = KhoaNhapKho(db, dotId);
        if (dot.TrangThai != TK.NHAP) throw new LoiNghiepVu("Đợt nhập kho đã xác nhận, không đổi người nhận được.");
        var cu = dot.NguoiNhan;
        if (cu?.Id == moi.Id) throw new LoiNghiepVu("Người này đã là người nhận của đợt.");
        dot.NguoiNhanId = moi.Id;
        db.SaveChanges();
        static string Ten(NguoiDung? u) => u is null ? "chưa có" : u.HoTen != "" ? u.HoTen : u.Username;
        db.Ghi(HD.SUA, nd, doiTuong: "ho_so.DotNhapKho", doiTuongId: dot.Id, moTa: $"Đổi người nhận đợt nhập kho {dot.Id}: {Ten(cu)} → {Ten(moi)}");
    });

    public static void ThemVaoDotNhapKho(KhoDb db, long dotId, ICollection<long> ids) => db.TronVen(() =>
    {
        if (KhoaNhapKho(db, dotId).TrangThai != TK.NHAP) throw new LoiNghiepVu("Đợt nhập kho đã xác nhận.");
        if (db.HoSo.Where(h => ids.Contains(h.Id) && h.TrangThai == TT.DA_NOP_LUU && h.DotNhapKhoId == null).ExecuteUpdate(s => s.SetProperty(h => h.DotNhapKhoId, dotId)) != ids.Distinct().Count())
            throw new LoiNghiepVu("Chỉ thêm được hồ sơ đã nộp lưu, chưa thuộc đợt nhập kho nào.");
    });

    public static void BoKhoiDotNhapKho(KhoDb db, long dotId, long hoSoId) => db.TronVen(() =>
    {
        if (KhoaNhapKho(db, dotId).TrangThai != TK.NHAP) throw new LoiNghiepVu("Đợt nhập kho đã xác nhận.");
        db.HoSo.Where(h => h.Id == hoSoId && h.DotNhapKhoId == dotId).ExecuteUpdate(s => s.SetProperty(h => h.DotNhapKhoId, (long?)null));
    });

    /// <summary>xep: hồ sơ → Hop (bỏ vào hộp/cặp/bìa) hoặc ViTri (để rời tại tầng kệ đó). Chỉ người quản lý kho được giao nhận xác nhận.</summary>
    public static void XacNhanNhapKho(KhoDb db, long dotId, NguoiDung nd, Dictionary<long, IThucThe> xep) => db.TronVen(() =>
    {
        var dot = KhoaNhapKho(db, dotId);
        if (dot.TrangThai != TK.NHAP) throw new LoiNghiepVu("Đợt đã nhập kho.");
        if (dot.NguoiNhanId != nd.Id) throw new LoiNghiepVu("Chỉ người quản lý kho được ghi trong đợt mới xác nhận nhập kho.");
        var ds = db.KhoaDong<HoSo>(db.HoSo.Where(h => h.DotNhapKhoId == dot.Id).Select(h => h.Id).ToList());
        if (ds.Count == 0) throw new LoiNghiepVu("Đợt chưa có hồ sơ.");
        if (!ds.Select(h => h.Id).ToHashSet().SetEquals(xep.Keys)) throw new LoiNghiepVu("Phải chọn hộp/cặp/bìa hoặc tầng kệ cho tất cả hồ sơ.");
        var dsHop = xep.Values.OfType<Hop>().DistinctBy(h => h.Id).ToList();
        foreach (var h in dsHop) if (!h.ConSuDung) throw new LoiNghiepVu($"{h} đã ngừng sử dụng.");
        foreach (var v in xep.Values.OfType<ViTri>().DistinctBy(v => v.Id)) QuanLyKho.KiemTraNoiDeRoi(db, v);
        foreach (var h in ds)
        {
            if (h.TrangThai != TT.DA_NOP_LUU) throw new LoiNghiepVu($"{h} không ở trạng thái đã nộp lưu.");
            (h.HopId, h.ViTriId) = ((xep[h.Id] as Hop)?.Id, (xep[h.Id] as ViTri)?.Id);
            h.TrangThai = TT.TRONG_KHO;
            db.SaveChanges();
        }
        foreach (var h in dsHop) db.CapNhatTuDen(h.Id);
        (dot.TrangThai, dot.ThoiDiemNhapKho) = (TK.DA_NHAP_KHO, Gio.BayGio());
        db.SaveChanges();
    });

    // ---------------- Nhập từ tệp (danh sách M04) ----------------

    /// <summary>Tên cột chấp nhận (không dấu, chữ thường) → trường.</summary>
    private static readonly Dictionary<string, string> COT_HO_SO = new()
    {
        ["ma"] = "ma", ["ma ho so"] = "ma", ["ky hieu thong tin"] = "ma",
        ["ma_loai"] = "ma_loai", ["ma loai"] = "ma_loai", ["so va ky hieu ho so"] = "ma_loai", ["so ky hieu danh muc"] = "ma_loai",
        ["tieu_de"] = "tieu_de", ["tieu de"] = "tieu_de", ["tieu de ho so/don vi bao quan"] = "tieu_de", ["tieu de ho so"] = "tieu_de",
        ["thoi_gian_bat_dau"] = "bat_dau", ["thoi gian bat dau"] = "bat_dau", ["thoi_gian_ket_thuc"] = "ket_thuc", ["thoi gian ket thuc"] = "ket_thuc",
        ["so_to"] = "so_to", ["so to"] = "so_to", ["so to/so trang"] = "so_to", ["so to/ so trang"] = "so_to", ["so trang"] = "so_to",
        ["hinh_thuc"] = "hinh_thuc", ["hinh thuc"] = "hinh_thuc", ["ghi_chu"] = "ghi_chu", ["ghi chu"] = "ghi_chu",
        ["tap_so"] = "tap_so", ["tap so"] = "tap_so", ["tong_so_tap"] = "tong_so_tap", ["tong so tap"] = "tong_so_tap",
    };

    public static List<Dictionary<string, string>> DocTepHoSo(IFormFile tep) => BangExcel.DocTep(tep, COT_HO_SO, ["tieu_de"]);
    internal static string BoCham0(string s) => s.EndsWith(".0", StringComparison.Ordinal) ? s[..^2] : s;

    private static int? SoNguyen(string? v, string ten, List<string> loi, string n, bool batBuoc = false)
    {
        var g = BoCham0((v ?? "").Trim());
        if (g == "") { if (batBuoc) loi.Add($"Dòng {n}: thiếu {ten}."); return null; }
        if (int.TryParse(g, NumberStyles.None, CultureInfo.InvariantCulture, out var so) && so > 0) return so;
        loi.Add($"Dòng {n}: {ten} '{v}' phải là số nguyên dương.");
        return null;
    }

    /// <summary>
    /// Danh sách M04 do đơn vị nhập từ tệp. Kiểm tra toàn bộ, không ghi gì. Ký hiệu thông tin do cán bộ lưu trữ ghi khi tiếp nhận (05/12/2026):
    /// cột mã trong tệp của đơn vị (nếu có) không được dùng.
    /// </summary>
    public static (List<HoSo> Ds, List<string> Loi) KiemTraDongHoSo(KhoDb db, List<Dictionary<string, string>> ds, long donViId)
    {
        var (loi, kq) = (new List<string>(), new List<HoSo>());
        var loaiHl = db.LoaiHieuLuc().Include(l => l.Bang).ToDictionary(l => l.Ma);
        foreach (var d in ds)
        {
            var n = d["_dong"];
            string G(string k) => d.GetValueOrDefault(k, "");
            if (BangExcel.LaDongViDu(G("tieu_de"))) { loi.Add($"Dòng {n}: dòng ví dụ của tệp mẫu, hãy xóa trước khi nhập."); continue; }
            var thieu = new[] { "tieu_de", "bat_dau", "ket_thuc", "so_to", "ma_loai" }.Where(k => G(k) == "").ToList();
            if (thieu.Count > 0) { loi.Add($"Dòng {n}: thiếu {string.Join(", ", thieu)}."); continue; }
            var h = new HoSo
            {
                DonViId = donViId, TieuDe = G("tieu_de"), ThoiGianBatDau = G("bat_dau"), ThoiGianKetThuc = G("ket_thuc"), GhiChu = G("ghi_chu"),
                SoToTrang = SoNguyen(G("so_to"), "số tờ/số trang", loi, n, true), TapSo = SoNguyen(G("tap_so"), "tập số", loi, n), TongSoTap = SoNguyen(G("tong_so_tap"), "tổng số tập", loi, n),
                HinhThuc = ChuViet.KhongDau(G("hinh_thuc")) is "dien tu" or "dien_tu" or "dt" ? HoSo.CacHinhThuc.DIEN_TU : HoSo.CacHinhThuc.GIAY,
            };
            var maLoai = BoCham0(G("ma_loai"));
            if (loaiHl.GetValueOrDefault(maLoai) is not { } loai) { loi.Add($"Dòng {n}: số ký hiệu '{maLoai}' không có trong danh mục đang hiệu lực."); continue; }
            (h.LoaiHoSo, h.LoaiHoSoId) = (loai, loai.Id);
            h.GanThoiHanTuDanhMuc();
            var l = h.KiemTraDayDu(db);
            if (l.Count > 0) loi.AddRange(l.Select(x => $"Dòng {n}: {x.O}: {x.Loi}"));
            else kq.Add(h);
        }
        if (kq.Count == 0 && loi.Count == 0) loi.Add("Tệp không có dòng dữ liệu nào.");
        return (kq, loi);
    }

    public static int LuuHoSoTuTep(KhoDb db, List<HoSo> ds, NguoiDung nd, long dotId, string tenTep) => db.TronVen(() =>
    {
        var dot = KhoaDot(db, dotId);
        if (!dot.SuaDuoc) throw new LoiNghiepVu("Đợt nộp lưu đã gửi.");
        foreach (var h in ds) (h.NguoiTaoId, h.DotNopLuuId, h.TrangThai) = (nd.Id, dot.Id, TT.NHAP);
        db.ThemHangLoat(ds);
        db.Ghi(HD.NHAP_DU_LIEU, nd, doiTuong: DOT, doiTuongId: dot.Id, moTa: $"Nhập {ds.Count} hồ sơ từ tệp {tenTep}",
            sau: new Tui { ["so_ho_so"] = ds.Count, ["tep"] = tenTep, ["ids"] = ds.Take(500).Select(h => h.Id).ToList() });
        return ds.Count;
    });

    /// <summary>Tệp mẫu danh sách hồ sơ (M04) để nhập vào đợt nộp lưu.</summary>
    public static byte[] TepMauDot() => BangExcel.TaoMau("Ho so",
        ["Mã loại", "Tiêu đề", "Thời gian bắt đầu", "Thời gian kết thúc", "Số tờ", "Hình thức", "Tập số", "Tổng số tập", "Ghi chú"],
        [["1203", BangExcel.DAU_VI_DU + " Chứng từ kế toán ngày 02/01/2024", "02/01/2024", "02/01/2024", 150, "Giấy", "", "", ""],
         ["1203", BangExcel.DAU_VI_DU + " Chứng từ kế toán ngày 03/01/2024", "03/01/2024", "03/01/2024", 320, "Giấy", 1, 2, "Tập 1/2"]],
        [("Mã loại", "Có", "Số, ký hiệu loại hồ sơ trong danh mục ĐANG HIỆU LỰC (trang Danh mục). Thời hạn bảo quản lấy theo danh mục, không ghi trong tệp."),
         ("Tiêu đề", "Có", "Tiêu đề hồ sơ/đơn vị bảo quản."),
         ("Thời gian bắt đầu / kết thúc", "Có", "dd/mm/yyyy (hoặc mm/yyyy, yyyy)."),
         ("Số tờ", "Có", "Số nguyên dương (số tờ, số trang)."),
         ("Hình thức", "Không", "Giấy hoặc Điện tử. Để trống = Giấy."),
         ("Tập số / Tổng số tập", "Không", "Hồ sơ nhiều tập: tập số mấy trên tổng số tập."),
         ("Ghi chú", "Không", "")],
        doRong: [10, 55, 16, 16, 8, 10, 8, 10, 24], cotChu: [0, 2, 3], ghiChuCuoi: "Không ghi mã hồ sơ (ký hiệu thông tin): cán bộ lưu trữ ghi khi tiếp nhận.");

    /// <summary>Tệp mẫu sổ quản lý hồ sơ cũ: đúng các tiêu đề cột mà chức năng Nhập sổ cũ nhận ra.</summary>
    public static byte[] TepMauSoCu() => BangExcel.TaoMau("So cu",
        ["STT", "Ngày tháng nhập", "Tài liệu của đơn vị", "Hộp/cặp số", "Hồ sơ số/đơn vị bảo quản", "Tiêu đề hồ sơ/đơn vị bảo quản", "Thời gian", "Thời hạn bảo quản", "Ngày công việc kết thúc",
         "Số tờ", "Giá số", "Ghi chú"],
        [[1, "15/03/2016", "Phòng Kế toán và ngân quỹ", "12", "3", BangExcel.DAU_VI_DU + " Chứng từ kế toán tháng 01/2015", "01/01/2015 - 31/01/2015", "20 năm", "31/01/2015", 210, "VH-D01-K01-T01", ""],
         [2, "15/03/2016", "Phòng Tổng hợp", "13", "1", BangExcel.DAU_VI_DU + " Hồ sơ hội nghị ví dụ năm 2015", "2015", "Vĩnh viễn", "", 45, "", ""]],
        [("STT", "Không", "Số thứ tự trong sổ."),
         ("Ngày tháng nhập", "Không", "Ngày hồ sơ nhập kho (dd/mm/yyyy)."),
         ("Tài liệu của đơn vị", "Nên có", "Tên đơn vị như ghi trong sổ; bước xem trước sẽ chọn đơn vị trong hệ thống cho từng tên."),
         ("Hộp/cặp số, Hồ sơ số, Giá số", "Không", "Giữ nguyên văn để đối chiếu (không dùng làm số trong phông)."),
         ("Tiêu đề hồ sơ/đơn vị bảo quản", "Có", "Dòng không có tiêu đề bị bỏ qua."),
         ("Thời gian", "Nên có", "'dd/mm/yyyy - dd/mm/yyyy', 'mm/yyyy' hoặc năm. Sổ thật có thể dùng tên cột 'Ngày tháng BĐ - KT'."),
         ("Thời hạn bảo quản", "Nên có", "'Vĩnh viễn' hoặc 'N năm'. Trống hoặc không đọc được thì hồ sơ gắn 'cần rà soát' (hệ thống không tự đoán)."),
         ("Ngày công việc kết thúc", "Không", "Nếu có thì dùng làm năm kết thúc để tính thời hạn."),
         ("Số tờ", "Nên có", "Số nguyên."),
         ("Ghi chú", "Không", "")],
        doRong: [6, 14, 26, 10, 12, 50, 26, 14, 14, 8, 16, 20], cotChu: [1, 3, 4, 6, 8],
        ghiChuCuoi: "Mỗi trang tính là một sổ hoặc một phần sổ; có thể có nhiều trang tính. Hồ sơ nhập vào trạng thái 'Đã nộp lưu, chưa vào kho'.");

    // ---------------- Sổ quản lý hồ sơ cũ ----------------

    [GeneratedRegex(@"\(.*?\)")] private static partial Regex TrongNgoac();
    [GeneratedRegex(@"^(phong|to|bo phan)\s+")] private static partial Regex DauPhong();
    [GeneratedRegex(@"'.*?'|\(.*?\)|\d+")] private static partial Regex PhanRieng();

    public static string KhoaDonViSoCu(SoCu.DongTep d) => d.Chu("don_vi") is { Length: > 0 } s ? s : "(để trống)";

    /// <summary>Gợi ý đơn vị cho tên ghi trong sổ cũ, so theo mã hoặc tên đơn vị (không dấu). Người dùng xác nhận.</summary>
    public static DonVi? GoiYDonVi(List<DonVi> dsDonVi, string chu)
    {
        var t = DauPhong().Replace(TrongNgoac().Replace(ChuViet.KhongDau(chu), " ").Trim(), "").Trim();
        return t == "" ? null : dsDonVi.Find(d => ChuViet.KhongDau(d.Ma) == t || DauPhong().Replace(ChuViet.KhongDau(d.Ten), "") == t);
    }

    /// <summary>Số liệu xem trước cho từng trang tính và từng tên đơn vị ghi trong sổ.</summary>
    public static Tui TomTatSoCu(Dictionary<string, SoCu.TrangSo> trang)
    {
        var (dsTrang, donVi, viDu, lyDo) = (new List<Tui>(), new Dictionary<string, int>(), new List<object>(), new Dictionary<string, int>());
        foreach (var (ten, v) in trang)
        {
            var (raSoat, ghiNhan) = (0, 0);
            foreach (var d in v.Dong)
            {
                var k = KhoaDonViSoCu(d);
                donVi[k] = donVi.GetValueOrDefault(k) + 1;
                var (_, rs, gn) = SoCu.ChuyenDong(d);
                if (rs.Count > 0) raSoat++;
                if (gn.Count > 0) ghiNhan++;
                foreach (var x in rs)
                {
                    var l = PhanRieng().Replace(x, "…");
                    lyDo[l] = lyDo.GetValueOrDefault(l) + 1;
                    if (viDu.Count < 40) viDu.Add((ten, d.So, x));
                }
            }
            dsTrang.Add(new() { ["ten"] = ten, ["so_dong"] = v.Dong.Count, ["bo_qua"] = v.BoQua, ["ra_soat"] = raSoat, ["ghi_nhan"] = ghiNhan });
        }
        static List<object> Xep(Dictionary<string, int> d) => [.. d.OrderByDescending(x => x.Value).Select(x => (object)(x.Key, x.Value))];
        return new() { ["trang"] = dsTrang, ["don_vi"] = Xep(donVi), ["vi_du"] = viDu, ["ly_do"] = Xep(lyDo) };
    }

    public static bool DaNhapTep(KhoDb db, string sha256) => db.NhatKyHeThong.FromSql(
        $"SELECT * FROM [dbo].[nhat_ky_nhatkyhethong] WHERE hanh_dong = {HD.NHAP_DU_LIEU} AND JSON_VALUE(du_lieu_sau, '$.sha256') = {sha256}").Any();

    /// <summary>
    /// anhXa: tên đơn vị ghi trong sổ → đơn vị (null: bỏ qua các dòng đó). Hồ sơ vào trạng thái "Đã nộp lưu, chưa vào kho", vị trí cũ giữ nguyên
    /// văn. mucTrang: mục danh mục chọn sẵn cho cả trang tính, chỉ áp cho dòng để trống thời hạn hoặc ghi "Chưa xác định"; dòng được gán vẫn
    /// ghi "cần rà soát" để đối chiếu bìa.
    /// </summary>
    public static (int So, int RaSoat, int BoQua) NhapSoCu(KhoDb db, Dictionary<string, SoCu.TrangSo> trang, List<string> chonTrang, Dictionary<string, DonVi?> anhXa,
        NguoiDung nd, string tenTep, string sha256, Dictionary<string, LoaiHoSo> mucTrang) => db.TronVen(() =>
    {
        if (DaNhapTep(db, sha256)) throw new LoiNghiepVu("Tệp này đã được nhập trước đây (trùng nội dung). Không nhập lại để tránh trùng hồ sơ.");
        var thieu = chonTrang.SelectMany(t => trang[t].Dong).Select(KhoaDonViSoCu).Distinct().Where(k => !anhXa.ContainsKey(k)).Order(ThuTuPython.Chung).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu("Chưa chọn đơn vị cho: " + string.Join(", ", thieu));
        var (ds, boQua, raSoat, soGan) = (new List<HoSo>(), 0, 0, 0);
        foreach (var ten in chonTrang)
            foreach (var d in trang[ten].Dong)
            {
                if (anhXa[KhoaDonViSoCu(d)] is not { } dv) { boQua++; continue; }
                var (h, rs, _) = SoCu.ChuyenDong(d);
                if (mucTrang.GetValueOrDefault(ten) is { } muc && h.ThoiHanLoai == K.KHAC && h.ThoiHanHienThi.Trim().ToLowerInvariant() is "" or "chưa xác định")
                {
                    muc = mucTrang[ten];
                    var canCu = $"Mục {muc.Ma} danh mục, chọn khi nhập sổ cũ cho cả trang tính {ten}";
                    (h.LoaiHoSoId, h.ThoiHanLoai, h.ThoiHanSoNam) = (muc.Id, muc.LoaiThoiHan, muc.SoNam);
                    (h.ThoiHanHienThi, h.ThoiHanCanCu) = (muc.ThoiHanHienThi[..Math.Min(300, muc.ThoiHanHienThi.Length)], canCu[..Math.Min(300, canCu.Length)]);
                    rs.Add("Thời hạn gán theo mục danh mục chọn cho cả trang tính, chưa đối chiếu bìa hồ sơ.");
                    soGan++;
                }
                (h.DonViId, h.Nguon, h.TrangThai, h.NguoiTaoId, h.CanRaSoat) = (dv.Id, HoSo.CacNguon.DU_LIEU_CU, TT.DA_NOP_LUU, nd.Id, string.Join('\n', rs));
                var stt = BangExcel.OChu(d.O("stt"));
                h.SoCuNguon = $"{tenTep[..Math.Min(150, tenTep.Length)]} · {ten} · dòng {d.So}" + (stt != "" ? $" · STT {stt}" : "");
                if (rs.Count > 0) raSoat++;
                ds.Add(h);
            }
        if (ds.Count == 0) throw new LoiNghiepVu("Không có dòng nào để nhập.");
        db.ThemHangLoat(ds);
        db.Ghi(HD.NHAP_DU_LIEU, nd, doiTuong: "tai_khoan.NguoiDung", doiTuongId: nd.Id,
            moTa: $"Nhập {ds.Count} hồ sơ từ sổ cũ {tenTep} ({raSoat} hồ sơ cần rà soát)" + (soGan > 0 ? $"; gán thời hạn theo mục danh mục cho {soGan} hồ sơ" : ""),
            sau: new Tui
            {
                ["so_ho_so"] = ds.Count, ["can_ra_soat"] = raSoat, ["gan_theo_muc"] = soGan, ["muc_trang"] = new Tui(mucTrang.ToDictionary(x => x.Key, x => (object?)x.Value.Ma)),
                ["bo_qua"] = boQua, ["tep"] = tenTep, ["sha256"] = sha256, ["trang_tinh"] = chonTrang.Order(ThuTuPython.Chung).ToList(),
                ["id_dau"] = ds[0].Id, ["id_cuoi"] = ds[^1].Id, ["anh_xa_don_vi"] = new Tui(anhXa.ToDictionary(x => x.Key, x => (object?)x.Value?.Ma)),
            });
        return (ds.Count, raSoat, boQua);
    });

    // ---------------- Đề xuất xóa hồ sơ đã duyệt hoặc đã vào kho ----------------

    private static readonly string[] PHIEU_MO = [PhieuYeuCau.CacTrangThai.CHO_KIEM_TRA, PhieuYeuCau.CacTrangThai.CHO_DUYET, PhieuYeuCau.CacTrangThai.DA_DUYET, PhieuYeuCau.CacTrangThai.DANG_SU_DUNG];
    private static readonly string[] DIEU_CHUYEN_MO = [DotDieuChuyen.CacTrangThai.NHAP, DotDieuChuyen.CacTrangThai.CHO_XAC_NHAN];

    /// <summary>null nếu đề xuất xóa được; ngược lại câu giải thích vì sao không.</summary>
    public static string? LyDoKhongDeXuatXoa(KhoDb db, HoSo h) =>
        h.TrangThai is not (TT.DA_NOP_LUU or TT.TRONG_KHO) ? "Chỉ đề xuất xóa hồ sơ đã phê duyệt nộp lưu hoặc đã vào kho. Hồ sơ chưa duyệt thì hủy ở bước đang xử lý; "
            + "hồ sơ đã có quyết định hủy, đã tiêu hủy hoặc đã chuyển đi thì theo thủ tục riêng."
        : db.DeXuatXoa.Any(x => x.HoSoId == h.Id && x.TrangThai == TX.CHO_DUYET) ? "Hồ sơ đang có một đề xuất xóa chờ lãnh đạo duyệt."
        : db.HoSo.Where(x => x.Id == h.Id).DangXetHuy().Any() ? "Hồ sơ đang nằm trong danh mục của một đợt xét hủy chưa kết thúc."
        : db.PhieuYeuCau.Any(p => p.DsHoSo.Any(x => x.Id == h.Id) && PHIEU_MO.Contains(p.TrangThai)) ? "Hồ sơ đang có phiếu khai thác chưa hoàn tất (chờ duyệt, chờ giao hoặc đang sử dụng)."
        : db.DongDieuChuyen.Any(d => d.HoSoId == h.Id && DIEU_CHUYEN_MO.Contains(d.Dot.TrangThai)) ? "Hồ sơ đang nằm trong một đợt điều chuyển chưa xong."
        : h.DotNhapKho?.TrangThai == TK.NHAP ? "Hồ sơ đang nằm trong đợt nhập kho chưa xác nhận. Bỏ hồ sơ khỏi đợt nhập kho trước."
        : null;

    public static DeXuatXoa DeXuatXoaHoSo(KhoDb db, long id, NguoiDung nd, string? lyDo) => db.TronVen(() =>
    {
        if (!db.CoQuyen(nd, QH.DE_XUAT_XOA)) throw new LoiNghiepVu("Bạn không có quyền đề xuất xóa hồ sơ.");
        var ly = CatLyDo(lyDo);
        var h = KhoaHoSo(db, id);
        if (LyDoKhongDeXuatXoa(db, h) is { } loi) throw new LoiNghiepVu(loi);
        var dx = new DeXuatXoa { HoSoId = h.Id, LyDo = ly, NguoiDeXuatId = nd.Id, TrangThaiHsLucDeXuat = h.TrangThai };
        db.Add(dx);
        db.SaveChanges();
        db.Ghi(HD.TAO, nd, doiTuong: "ho_so.DeXuatXoa", doiTuongId: dx.Id, moTa: $"Đề xuất xóa hồ sơ {(h.Ma != "" ? h.Ma : h.Id)}: {ly}",
            sau: new Tui { ["ho_so"] = h.Id, ["trang_thai_ho_so"] = h.TrangThai });
        return dx;
    });

    /// <summary>viec: "duyet" | "tu_choi" (lãnh đạo, không phải người đề xuất) | "rut" (chính người đề xuất).</summary>
    public static DeXuatXoa XuLyDeXuatXoa(KhoDb db, long id, NguoiDung nd, string viec, string? lyDo = "") => db.TronVen(() =>
    {
        const string DX = "ho_so.DeXuatXoa";
        var dx = db.KhoaMot<DeXuatXoa>(id)!;
        if (dx.TrangThai != TX.CHO_DUYET) throw new LoiNghiepVu("Đề xuất này đã được xử lý.");
        var choDuyet = new Tui { ["trang_thai"] = TX.CHO_DUYET };
        if (viec == "rut")
        {
            if (dx.NguoiDeXuatId != nd.Id) throw new LoiNghiepVu("Chỉ người đề xuất mới rút lại được.");
            dx.TrangThai = TX.RUT_LAI;
            db.SaveChanges();
            db.Ghi(HD.SUA, nd, doiTuong: DX, doiTuongId: dx.Id, moTa: "Rút lại đề xuất xóa hồ sơ", truoc: choDuyet, sau: new Tui { ["trang_thai"] = TX.RUT_LAI });
            return dx;
        }
        if (viec is not ("duyet" or "tu_choi")) throw new LoiNghiepVu("Thao tác không hợp lệ.");
        if (!db.CoQuyen(nd, QH.DUYET_XOA)) throw new LoiNghiepVu("Bạn không có quyền duyệt đề xuất xóa hồ sơ.");
        if (dx.NguoiDeXuatId == nd.Id) throw new LoiNghiepVu("Người đề xuất không tự duyệt đề xuất của mình.");
        if (viec == "tu_choi")
        {
            (dx.LyDoTuChoi, dx.TrangThai, dx.NguoiDuyetId, dx.ThoiDiemDuyet) = (CatLyDo(lyDo), TX.TU_CHOI, nd.Id, Gio.BayGio());
            db.SaveChanges();
            db.Ghi(HD.SUA, nd, doiTuong: DX, doiTuongId: dx.Id, moTa: $"Không duyệt đề xuất xóa hồ sơ: {dx.LyDoTuChoi}", truoc: choDuyet, sau: new Tui { ["trang_thai"] = TX.TU_CHOI });
            return dx;
        }
        var h = KhoaHoSo(db, dx.HoSoId);
        // Kiểm tra lại: từ lúc đề xuất, hồ sơ có thể đã vào danh mục hủy, có phiếu mượn...
        dx.TrangThai = TX.RUT_LAI; // tạm, để kiểm tra không tính chính đề xuất này là "đang chờ"
        db.SaveChanges();
        if (LyDoKhongDeXuatXoa(db, h) is { } loi) throw new LoiNghiepVu("Không xóa được lúc này: " + loi);
        var truoc = new Tui { ["trang_thai"] = h.TrangThai, ["hop"] = h.HopId, ["vi_tri"] = h.ViTriId, ["ma"] = h.Ma, ["phong"] = h.PhongId, ["so_quan_ly"] = h.SoQuanLy, ["ho_so_so"] = h.HoSoSo };
        dx.NoiDatCu = h.Hop is { } hop ? $"Hộp/cặp/bìa {hop.Ma}" : h.ViTri is { } vt ? $"Để rời tại {vt.Ma}" : "";
        // Giữ phông, số quản lý, hồ sơ số để còn đối chiếu M04, M07 đã ký; không dùng lại các số này. Chỉ gỡ khỏi hộp, vị trí.
        (h.TrangThai, h.HopId, h.ViTriId) = (TT.HUY_NHAP, null, null);
        db.SaveChanges();
        (dx.TrangThai, dx.NguoiDuyetId, dx.ThoiDiemDuyet) = (TX.DA_DUYET, nd.Id, Gio.BayGio());
        db.SaveChanges();
        db.Ghi(HD.SUA, nd, doiTuong: HO_SO, doiTuongId: h.Id,
            moTa: $"Xóa hồ sơ theo đề xuất {dx.Id} của {(dx.NguoiDeXuat.HoTen != "" ? dx.NguoiDeXuat.HoTen : dx.NguoiDeXuat.Username)}: {dx.LyDo}",
            truoc: truoc, sau: new Tui { ["trang_thai"] = TT.HUY_NHAP, ["noi_dat_cu"] = dx.NoiDatCu });
        return dx;
    });
}
