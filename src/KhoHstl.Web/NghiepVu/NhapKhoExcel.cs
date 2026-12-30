using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;
using TB = KhoHstl.DuLieu.BangDanhMuc.CacTrangThai;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Nhập nhanh hồ sơ (đã có trên kệ) từ tệp Excel thẳng vào kho: mỗi dòng một hồ sơ, kèm nơi đặt (số hộp/cặp/bìa hoặc mã tầng kệ). Thời hạn chỉ
/// lấy từ chính tệp hoặc từ danh mục theo cột "Mã loại"; không tự đoán. Thiếu thông tin thì vẫn nhập nhưng gắn "cần rà soát"; lỗi chặn (thiếu
/// mã, trùng mã, sai nơi đặt...) thì không nhập dòng nào cho tới khi sửa tệp.
/// </summary>
public static class NhapKhoExcel
{
    /// <summary>Tên cột (không dấu, chữ thường) → khóa.</summary>
    private static readonly Dictionary<string, string> COT = new()
    {
        ["ma ho so"] = "ma", ["ma"] = "ma", ["ky hieu thong tin"] = "ma", ["tieu de"] = "tieu_de", ["tieu de ho so"] = "tieu_de", ["tieu de ho so/don vi bao quan"] = "tieu_de",
        ["don vi"] = "don_vi", ["ma don vi"] = "don_vi", ["phong"] = "don_vi",
        ["thoi gian bat dau"] = "bat_dau", ["ngay bat dau"] = "bat_dau", ["tu ngay"] = "bat_dau",
        ["thoi gian ket thuc"] = "ket_thuc", ["ngay ket thuc"] = "ket_thuc", ["den ngay"] = "ket_thuc",
        ["thoi han"] = "thoi_han", ["thoi han bao quan"] = "thoi_han", ["ma loai"] = "ma_loai", ["ma loai (qd 1876)"] = "ma_loai", ["muc qd 1876"] = "ma_loai",
        ["so to"] = "so_to", ["so to/so trang"] = "so_to", ["so trang"] = "so_to",
        ["noi dat"] = "noi_dat", ["ma tang ke"] = "noi_dat", ["so hop"] = "noi_dat", ["vi tri"] = "noi_dat", ["ghi chu"] = "ghi_chu",
    };
    private static readonly (string Khoa, string Ten)[] BAT_BUOC = [("ma", "Mã hồ sơ"), ("tieu_de", "Tiêu đề"), ("don_vi", "Đơn vị"), ("noi_dat", "Nơi đặt")];
    private const int TOI_DA_DONG = 5000;

    public sealed record Dong(int So, HoSo HoSo, DonVi DonVi, IThucThe Noi, List<string> RaSoat);

    private static string? TenCot(object? v) => COT.GetValueOrDefault(ChuViet.KhongDau(BangExcel.OChu(v)).Trim(' ', '*', ':').Trim());

    /// <summary>Đọc trang tính đầu tiên, giữ nguyên kiểu ô (ngày, số, chữ).</summary>
    public static List<SoCu.DongTep> DocTep(byte[] nd)
    {
        List<List<object?>> dong;
        try { dong = BangExcel.DocTrang(nd, true)[0].Dong; }
        catch (Exception) { throw new LoiNghiepVu("Không đọc được tệp. Hãy lưu lại dạng Excel (.xlsx)."); }
        var i = dong.Take(10).ToList().FindIndex(r => r.ConvertAll(TenCot) is var t && t.Contains("ma") && t.Contains("tieu_de"));
        if (i < 0) throw new LoiNghiepVu("Không thấy dòng tiêu đề cột (cần có cột 'Mã hồ sơ' và 'Tiêu đề'). Dùng tệp mẫu.");
        var ten = dong[i].ConvertAll(TenCot);
        var thieu = BAT_BUOC.Where(b => !ten.Contains(b.Khoa)).Select(b => b.Ten).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu("Thiếu cột: " + string.Join(", ", thieu) + ".");
        var kq = new List<SoCu.DongTep>();
        for (var k = i + 1; k < dong.Count; k++)
        {
            if (dong[k].All(c => SoCu.Chu(c) == "")) continue;
            var d = new SoCu.DongTep(k + 1);
            for (var j = 0; j < ten.Count && j < dong[k].Count; j++) if (ten[j] is { } t) d[t] = dong[k][j];
            kq.Add(d);
        }
        if (kq.Count == 0) throw new LoiNghiepVu("Tệp không có dòng hồ sơ nào.");
        return kq.Count <= TOI_DA_DONG ? kq : throw new LoiNghiepVu($"Tệp có {kq.Count} dòng; mỗi lần nhập tối đa {TOI_DA_DONG} dòng, hãy chia tệp.");
    }

    /// <summary>Danh mục để tra "Mã loại": bảng đang hiệu lực; chưa có thì bảng nháp mới nhất (chỉ lấy thời hạn).</summary>
    private static BangDanhMuc? BangDung(KhoDb db) => db.BangDanhMuc.Where(b => b.TrangThai == TB.HIEU_LUC).OrderByDescending(b => b.HieuLucTu).FirstOrDefault()
        ?? db.BangDanhMuc.Where(b => b.TrangThai == TB.NHAP).OrderByDescending(b => b.NgayTao).FirstOrDefault();

    /// <summary>Kiểm tra toàn bộ, không ghi gì. Trả về các dòng đã chuẩn bị và danh sách lỗi chặn.</summary>
    public static (List<Dong> Dong, List<string> Loi) KiemTra(KhoDb db, List<SoCu.DongTep> ds, IQueryable<Hop> dsHop, IQueryable<ViTri> dsTang)
    {
        var (loi, kq) = (new List<string>(), new List<Dong>());
        var donVi = db.DonVi.Where(d => d.ConHieuLuc).ThuTuMacDinh().ToList();
        var (theoMa, theoTen) = (new Dictionary<string, DonVi>(), new Dictionary<string, DonVi>());
        foreach (var d in donVi) (theoMa[d.Ma.ToUpperInvariant()], theoTen[ChuViet.KhongDau(d.Ten)]) = (d, d);
        var bang = BangDung(db);
        var hieuLuc = bang?.TrangThai == TB.HIEU_LUC;
        var loai = bang is null ? [] : db.LoaiHoSo.Where(l => l.BangId == bang.Id).ToList().ToDictionary(l => l.Ma.ToUpperInvariant());
        var trongTep = new Dictionary<(long, string), int>();
        var noiDaTim = new Dictionary<string, (IThucThe? Noi, string Loi)>();
        (IThucThe? Noi, string Loi) Tim(string chu)
        {
            try
            {
                var noi = QuanLyKho.TimNoiDat(chu, dsHop, dsTang)!;
                if (noi is ViTri v) QuanLyKho.KiemTraNoiDeRoi(db, v);
                else if (noi is Hop { ConSuDung: false } h) return (null, $"{h} đã ngừng sử dụng.");
                return (noi, "");
            }
            catch (LoiNghiepVu e) { return (null, e.Message); }
        }
        foreach (var d in ds)
        {
            var n = d.So;
            var (ma, tieuDe, dvChu, noiChu) = (d.Chu("ma"), d.Chu("tieu_de"), d.Chu("don_vi"), d.Chu("noi_dat"));
            var thieu = BAT_BUOC.Where(b => d.Chu(b.Khoa) == "").Select(b => b.Ten).ToList();
            if (thieu.Count > 0) { loi.Add($"Dòng {n}: thiếu {string.Join(", ", thieu)}."); continue; }
            if (tieuDe.StartsWith("(Ví dụ", StringComparison.Ordinal)) { loi.Add($"Dòng {n}: dòng ví dụ của tệp mẫu, hãy xóa trước khi nhập."); continue; }
            if ((theoMa.GetValueOrDefault(dvChu.ToUpperInvariant()) ?? theoTen.GetValueOrDefault(ChuViet.KhongDau(dvChu))) is not { } dv)
            {
                loi.Add($"Dòng {n}: không có đơn vị '{dvChu}' (ghi mã đơn vị, ví dụ KTNQ).");
                continue;
            }
            if (ma.Length > 60) { loi.Add($"Dòng {n}: mã hồ sơ quá dài."); continue; }
            if (!trongTep.TryAdd((dv.Id, ma.ToUpperInvariant()), n)) { loi.Add($"Dòng {n}: mã {ma} trùng với dòng {trongTep[(dv.Id, ma.ToUpperInvariant())]} của tệp."); continue; }
            if (!noiDaTim.TryGetValue(noiChu, out var noi)) noiDaTim[noiChu] = noi = Tim(noiChu);
            if (noi.Noi is null) { loi.Add($"Dòng {n}: {noi.Loi}"); continue; }

            var raSoat = new List<string>();
            var (bdChu, bd) = SoCu.NgayTuO(d.O("bat_dau"));
            var (ktChu, kt) = SoCu.NgayTuO(d.O("ket_thuc"));
            if (bdChu != "" && bd is null) raSoat.Add($"Thời gian bắt đầu '{bdChu}' không đọc được.");
            if (kt is null) raSoat.Add(ktChu != "" ? $"Thời gian kết thúc '{ktChu}' không đọc được." : "Thiếu thời gian kết thúc (cần để tính thời hạn).");
            if (bd is not null && kt is not null && bd.Nam > kt.Nam) { loi.Add($"Dòng {n}: thời gian bắt đầu sau thời gian kết thúc."); continue; }

            var (thChu, maLoai) = (d.Chu("thoi_han"), d.Chu("ma_loai"));
            LoaiHoSo? lh = null;
            if (maLoai != "" && !loai.TryGetValue(maLoai.ToUpperInvariant(), out lh)) { loi.Add($"Dòng {n}: không có mã loại '{maLoai}' trong danh mục hồ sơ."); continue; }
            (string Loai, int? SoNam, string HienThi) th = lh is null ? (K.KHAC, null, "") : (lh.LoaiThoiHan, lh.SoNam, lh.ThoiHanHienThi);
            if (thChu != "")
            {
                th = SoCu.DocThoiHan(thChu);
                if (th.Loai == K.KHAC) raSoat.Add($"Thời hạn '{thChu}' không đọc được.");
                if (lh is not null && (th.Loai, th.SoNam) != (lh.LoaiThoiHan, lh.SoNam)) { loi.Add($"Dòng {n}: thời hạn '{thChu}' khác thời hạn của mã loại {lh.Ma} ({lh.ThoiHanHienThi})."); continue; }
            }
            else if (lh is null) raSoat.Add("Tệp không ghi thời hạn bảo quản.");

            var soToChu = d.Chu("so_to");
            var (soTo, lamSach) = SoCu.DocSoTo(d.O("so_to"));
            if (soToChu != "" && (soTo is null || lamSach)) raSoat.Add($"Số tờ '{soToChu}' cần kiểm tra lại.");
            var ghiChu = d.Chu("ghi_chu");
            if (lh is not null && !hieuLuc) ghiChu = (ghiChu != "" ? ghiChu + "\n" : "") + $"Thời hạn theo mục {lh.Ma} danh mục {bang!.SoQuyetDinh}.";
            kq.Add(new(n, new HoSo
            {
                Ma = ma, TieuDe = tieuDe.Length > 1000 ? tieuDe[..1000] : tieuDe, DonViId = dv.Id, ThoiGianBatDau = bd?.Chu ?? "", ThoiGianKetThuc = kt?.Chu ?? "", NamKetThuc = kt?.Nam,
                ThoiHanLoai = th.Loai, ThoiHanSoNam = th.SoNam, ThoiHanHienThi = th.HienThi.Length > 300 ? th.HienThi[..300] : th.HienThi,
                LoaiHoSoId = hieuLuc ? lh?.Id : null, SoToTrang = soTo, GhiChu = ghiChu, Nguon = HoSo.CacNguon.DU_LIEU_CU, TrangThai = TT.TRONG_KHO, CanRaSoat = string.Join('\n', raSoat),
                HopId = (noi.Noi as Hop)?.Id, ViTriId = (noi.Noi as ViTri)?.Id,
            }, dv, noi.Noi, raSoat));
        }
        // Trùng với hồ sơ đã có trong hệ thống (cùng đơn vị, chưa hủy nhập)
        var daCo = new HashSet<(long, string)>();
        foreach (var lo in kq.Chunk(1000))
        {
            var (dv, ma) = (lo.Select(k => k.DonVi.Id).Distinct().ToList(), lo.Select(k => k.HoSo.Ma.ToUpperInvariant()).ToList());
            foreach (var x in db.HoSo.Where(h => h.TrangThai != TT.HUY_NHAP && dv.Contains(h.DonViId) && ma.Contains(h.Ma.ToUpper())).Select(h => new { h.DonViId, h.Ma }).ToList())
                daCo.Add((x.DonViId, x.Ma.ToUpperInvariant()));
        }
        loi.AddRange(kq.Where(k => daCo.Contains((k.DonVi.Id, k.HoSo.Ma.ToUpperInvariant()))).Select(k => $"Dòng {k.So}: mã {k.HoSo.Ma} đã có trong đơn vị {k.DonVi.Ma}."));
        return (kq, loi);
    }

    /// <summary>Kiểm tra lại rồi ghi tất cả hoặc không ghi gì.</summary>
    public static (int So, int RaSoat) Nhap(KhoDb db, List<SoCu.DongTep> ds, IQueryable<Hop> dsHop, IQueryable<ViTri> dsTang, NguoiDung nd, string tenTep, string sha256) => db.TronVen(() =>
    {
        if (HoSoDichVu.DaNhapTep(db, sha256)) throw new LoiNghiepVu("Tệp này đã được nhập trước đây (trùng nội dung). Không nhập lại để tránh trùng.");
        var (kq, loi) = KiemTra(db, ds, dsHop, dsTang);
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Take(20));
        foreach (var k in kq) (k.HoSo.NguoiTaoId, k.HoSo.SoCuNguon) = (nd.Id, $"{(tenTep.Length > 150 ? tenTep[..150] : tenTep)} · dòng {k.So}");
        db.ThemHangLoat(kq.Select(k => k.HoSo));
        foreach (var id in kq.Select(k => k.Noi).OfType<Hop>().Select(h => h.Id).Distinct()) db.CapNhatTuDen(id);
        var raSoat = kq.Count(k => k.RaSoat.Count > 0);
        db.Ghi(HD.NHAP_DU_LIEU, nd, doiTuong: "tai_khoan.NguoiDung", doiTuongId: nd.Id, moTa: $"Nhập {kq.Count} hồ sơ vào kho từ tệp Excel {tenTep} ({raSoat} hồ sơ cần rà soát)",
            sau: new Tui
            {
                ["so_ho_so"] = kq.Count, ["can_ra_soat"] = raSoat, ["tep"] = tenTep, ["sha256"] = sha256, ["id_dau"] = kq[0].HoSo.Id, ["id_cuoi"] = kq[^1].HoSo.Id, ["kieu"] = "nhap_kho_excel",
            });
        return (kq.Count, raSoat);
    });

    public static byte[] TepMau()
    {
        var ngay = new DateOnly(2013, 1, 2);
        return BangExcel.TaoMauGon("Ho so", ["Mã hồ sơ", "Tiêu đề", "Đơn vị", "Thời gian bắt đầu", "Thời gian kết thúc", "Thời hạn", "Mã loại", "Số tờ", "Nơi đặt", "Ghi chú"],
            [["VD-KTNQ-CTKT-2013-0001", "(Ví dụ, xóa dòng này) Chứng từ kế toán ngày 02/01/2013", "KTNQ", ngay, ngay, "20 năm", "", 150, "VH-D01-K01-T01", ""],
             ["VD-KTNQ-HSTD-2015-0001", "(Ví dụ, xóa dòng này) Hồ sơ hết nợ tháng 01/2015", "KTNQ", "01/2015", "31/01/2015", "", "", "", "VH-KTNQ-0001", "Chưa rõ thời hạn: để trống"]],
            [("Mã hồ sơ", "Có", "Mã in trên nhãn QR. Không trùng trong cùng đơn vị."),
             ("Tiêu đề", "Có", "Tiêu đề hồ sơ/đơn vị bảo quản."),
             ("Đơn vị", "Có", "Mã đơn vị trong hệ thống (VD: KTNQ) hoặc đúng tên đơn vị."),
             ("Thời gian bắt đầu / kết thúc", "Nên có", "Ngày (dd/mm/yyyy), tháng (mm/yyyy) hoặc năm. Thiếu kết thúc thì hồ sơ gắn 'cần rà soát' vì chưa tính được thời hạn."),
             ("Thời hạn", "Nên có", "'Vĩnh viễn' hoặc 'N năm'. Để trống nếu chưa rõ (hồ sơ gắn 'cần rà soát')."),
             ("Mã loại", "Không", "Số, ký hiệu loại trong danh mục QĐ 1876 (VD: 1203). Có mã loại thì lấy thời hạn theo danh mục; nếu ghi cả Thời hạn thì hai giá trị phải khớp."),
             ("Số tờ", "Không", "Số nguyên."),
             ("Nơi đặt", "Có", "Mã tầng kệ (để rời, VD: VH-D01-K01-T01) hoặc số hộp/cặp/bìa đã khai báo."),
             ("Ghi chú", "Không", ""),
             ("", "", "Dòng tiêu đề giữ nguyên. Xóa 2 dòng ví dụ trước khi nhập. Mỗi tệp nhập 1 lần.")],
            [26, 50, 10, 16, 16, 12, 10, 8, 18, 30]);
    }
}
